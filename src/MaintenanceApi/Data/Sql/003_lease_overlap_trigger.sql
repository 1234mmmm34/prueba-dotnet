CREATE TRIGGER dbo.TR_Leases_PreventOverlap
ON dbo.Leases
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS
    (
        SELECT 1
        FROM inserted i
        INNER JOIN dbo.Leases l
            ON l.UnitId = i.UnitId
           AND l.Id <> i.Id
        WHERE l.StartDate <= ISNULL(i.EndDate, '9999-12-31')
          AND i.StartDate <= ISNULL(l.EndDate, '9999-12-31')
    )
    BEGIN
        THROW 50001, N'La unidad ya tiene un contrato que se traslapa con esas fechas.', 1;
    END
END
