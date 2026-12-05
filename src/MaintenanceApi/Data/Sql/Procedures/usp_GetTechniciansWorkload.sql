CREATE OR ALTER PROCEDURE dbo.usp_GetTechniciansWorkload
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OneMonthAgo DATETIME2 = DATEADD(MONTH, -1, SYSUTCDATETIME());

    WITH ActiveRequests AS
    (
        SELECT
            r.TechnicianId,
            COUNT(*) AS ActiveRequests
        FROM dbo.MaintenanceRequests r
        WHERE r.Status IN (N'Asignada', N'EnProgreso')
        GROUP BY r.TechnicianId
    ),
    VisitTotals AS
    (
        SELECT
            v.TechnicianId,
            SUM(CASE WHEN v.VisitDate >= @OneMonthAgo THEN 1 ELSE 0 END) AS VisitsLastMonth,
            SUM(v.Cost) AS TotalVisitCost
        FROM dbo.Visits v
        GROUP BY v.TechnicianId
    )
    SELECT
        t.Id                                             AS TechnicianId,
        t.FullName                                       AS FullName,
        t.Specialty                                      AS Specialty,
        ISNULL(ar.ActiveRequests, 0)                     AS ActiveRequests,
        ISNULL(vt.VisitsLastMonth, 0)                    AS VisitsLastMonth,
        CAST(ISNULL(vt.TotalVisitCost, 0) AS DECIMAL(12, 2)) AS TotalVisitCost
    FROM dbo.Technicians t
    LEFT JOIN ActiveRequests ar ON ar.TechnicianId = t.Id
    LEFT JOIN VisitTotals vt ON vt.TechnicianId = t.Id
    WHERE t.IsActive = 1
    ORDER BY ActiveRequests DESC, VisitsLastMonth DESC, t.FullName;
END
