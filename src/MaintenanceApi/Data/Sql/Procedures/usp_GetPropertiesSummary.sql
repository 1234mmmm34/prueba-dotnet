CREATE OR ALTER PROCEDURE dbo.usp_GetPropertiesSummary
    @From DATE = NULL,
    @To   DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromDate    DATETIME2 = CAST(@From AS DATETIME2);
    DECLARE @ToExclusive DATETIME2 = DATEADD(DAY, 1, CAST(@To AS DATETIME2));

    WITH RequestTotals AS
    (
        SELECT
            u.PropertyId,
            SUM(CASE WHEN r.Status = N'Abierta' THEN 1 ELSE 0 END) AS OpenRequests,
            SUM(CASE WHEN r.Status = N'Asignada' THEN 1 ELSE 0 END) AS AssignedRequests,
            SUM(CASE WHEN r.Status = N'EnProgreso' THEN 1 ELSE 0 END) AS InProgressRequests,
            SUM(CASE WHEN r.Status = N'Cerrada' THEN 1 ELSE 0 END) AS ClosedRequests,
            SUM(CASE WHEN r.Status = N'Cancelada' THEN 1 ELSE 0 END) AS CancelledRequests,
            AVG(CASE WHEN r.Status = N'Cerrada' THEN DATEDIFF(MINUTE, r.CreatedAt, r.ClosedAt) / 60.0 END) AS AvgResolutionHours
        FROM dbo.MaintenanceRequests r
        INNER JOIN dbo.Units u ON u.Id = r.UnitId
        WHERE (@FromDate IS NULL OR r.CreatedAt >= @FromDate)
          AND (@ToExclusive IS NULL OR r.CreatedAt < @ToExclusive)
        GROUP BY u.PropertyId
    ),
    VisitTotals AS
    (
        SELECT
            u.PropertyId,
            SUM(v.Cost) AS TotalVisitCost
        FROM dbo.Visits v
        INNER JOIN dbo.MaintenanceRequests r ON r.Id = v.MaintenanceRequestId
        INNER JOIN dbo.Units u ON u.Id = r.UnitId
        WHERE (@FromDate IS NULL OR v.VisitDate >= @FromDate)
          AND (@ToExclusive IS NULL OR v.VisitDate < @ToExclusive)
        GROUP BY u.PropertyId
    )
    SELECT
        p.Id                                             AS PropertyId,
        p.Name                                           AS PropertyName,
        p.City                                           AS City,
        ISNULL(rt.OpenRequests, 0)                       AS OpenRequests,
        ISNULL(rt.AssignedRequests, 0)                   AS AssignedRequests,
        ISNULL(rt.InProgressRequests, 0)                 AS InProgressRequests,
        ISNULL(rt.ClosedRequests, 0)                     AS ClosedRequests,
        ISNULL(rt.CancelledRequests, 0)                  AS CancelledRequests,
        CAST(rt.AvgResolutionHours AS DECIMAL(10, 2))    AS AvgResolutionHours,
        CAST(ISNULL(vt.TotalVisitCost, 0) AS DECIMAL(12, 2)) AS TotalVisitCost
    FROM dbo.Properties p
    LEFT JOIN RequestTotals rt ON rt.PropertyId = p.Id
    LEFT JOIN VisitTotals vt ON vt.PropertyId = p.Id
    ORDER BY p.Name
    OPTION (RECOMPILE);
END
