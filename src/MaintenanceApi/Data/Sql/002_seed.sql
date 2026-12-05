IF EXISTS (SELECT 1 FROM dbo.Properties)
    RETURN;

DECLARE @Now   DATETIME2 = SYSUTCDATETIME();
DECLARE @Today DATE      = CAST(@Now AS DATE);

INSERT INTO dbo.Properties (Name, Address, City)
VALUES
    (N'Torre Cumbres', N'Av. Paseo de los Leones 2500', N'Monterrey'),
    (N'Residencial Valle Oriente', N'Av. Lázaro Cárdenas 1000', N'San Pedro Garza García'),
    (N'Plaza Linda Vista', N'Av. Miguel Alemán 4500', N'Guadalupe');

INSERT INTO dbo.Units (PropertyId, Number, Floor, Type)
SELECT
    p.Id,
    CONCAT(f.Floor, N'0', s.Slot),
    f.Floor,
    CASE WHEN f.Floor = 1 THEN N'Local' ELSE N'Departamento' END
FROM dbo.Properties p
CROSS JOIN (VALUES (1), (2), (3), (4), (5)) AS f (Floor)
CROSS JOIN (VALUES (1), (2)) AS s (Slot);

INSERT INTO dbo.Tenants (FullName, Email, Phone)
VALUES
    (N'Ana Lucía Garza Treviño', N'ana.garza@example.com', '8111000001'),
    (N'Carlos Eduardo Martínez Salinas', N'carlos.martinez@example.com', '8111000002'),
    (N'María Fernanda López Cantú', N'maria.lopez@example.com', '8111000003'),
    (N'Jorge Alberto Hernández Villarreal', N'jorge.hernandez@example.com', '8111000004'),
    (N'Sofía Ramírez Elizondo', N'sofia.ramirez@example.com', '8111000005'),
    (N'Luis Fernando González Leal', N'luis.gonzalez@example.com', '8111000006'),
    (N'Daniela Torres Garza', N'daniela.torres@example.com', '8111000007'),
    (N'Ricardo Flores Montemayor', N'ricardo.flores@example.com', '8111000008'),
    (N'Valeria Sánchez de la Garza', N'valeria.sanchez@example.com', '8111000009'),
    (N'Alejandro Rodríguez Benavides', N'alejandro.rodriguez@example.com', '8111000010'),
    (N'Paola Cavazos Zambrano', N'paola.cavazos@example.com', '8111000011'),
    (N'Miguel Ángel Pérez Guerra', N'miguel.perez@example.com', '8111000012'),
    (N'Gabriela Morales Treviño', N'gabriela.morales@example.com', '8111000013'),
    (N'Fernando Castillo Rangel', N'fernando.castillo@example.com', '8111000014'),
    (N'Andrea Chapa Salazar', N'andrea.chapa@example.com', '8111000015'),
    (N'Roberto Medina Ochoa', N'roberto.medina@example.com', '8111000016'),
    (N'Natalia Vázquez Lozano', N'natalia.vazquez@example.com', '8111000017'),
    (N'Héctor Ruiz Garza', N'hector.ruiz@example.com', '8111000018'),
    (N'Lorena Saldaña Peña', N'lorena.saldana@example.com', '8111000019'),
    (N'Óscar Ibarra Quiroga', N'oscar.ibarra@example.com', '8111000020');

INSERT INTO dbo.Technicians (FullName, Specialty, IsActive)
VALUES
    (N'Raúl Esquivel Garza', N'Plomería', 1),
    (N'Iván Tamez Rocha', N'Electricidad', 1),
    (N'Mario Leal Cárdenas', N'General', 1),
    (N'Diego Fuentes Ayala', N'Plomería', 1),
    (N'Ernesto Villa Sáenz', N'Electricidad', 0);

SELECT ROW_NUMBER() OVER (ORDER BY PropertyId, Floor, Number) AS Ord, Id
INTO #Units
FROM dbo.Units;

SELECT ROW_NUMBER() OVER (ORDER BY Id) AS Ord, Id
INTO #Tenants
FROM dbo.Tenants;

SELECT ROW_NUMBER() OVER (ORDER BY Id) AS Ord, Id
INTO #Technicians
FROM dbo.Technicians;

INSERT INTO dbo.Leases (UnitId, TenantId, StartDate, EndDate, MonthlyRent)
SELECT
    u.Id,
    t.Id,
    DATEADD(DAY, -l.StartDaysAgo, @Today),
    CASE WHEN l.EndDaysFromToday IS NULL THEN NULL ELSE DATEADD(DAY, l.EndDaysFromToday, @Today) END,
    l.MonthlyRent
FROM
(
    VALUES
        (1, 1, 260, NULL, 14850.00),
        (2, 2, 280, 200, 15200.00),
        (3, 3, 300, NULL, 9550.00),
        (4, 4, 320, 220, 9900.00),
        (5, 5, 340, NULL, 10250.00),
        (6, 6, 360, 240, 10600.00),
        (11, 7, 380, NULL, 16950.00),
        (12, 8, 400, 260, 17300.00),
        (13, 9, 420, NULL, 11650.00),
        (14, 10, 440, 280, 12000.00),
        (15, 11, 460, NULL, 12350.00),
        (16, 12, 480, 300, 12700.00),
        (21, 13, 500, NULL, 19050.00),
        (22, 14, 520, 320, 19400.00),
        (23, 15, 540, NULL, 13750.00),
        (24, 16, 560, 340, 14100.00),
        (25, 17, 580, NULL, 14450.00),
        (26, 18, 600, 360, 14800.00),
        (7, 19, 900, -400, 7800.00),
        (17, 20, 800, -300, 8200.00),
        (27, 1, 1000, -500, 7500.00),
        (8, 2, 700, -350, 7900.00)
) AS l (UnitOrd, TenantOrd, StartDaysAgo, EndDaysFromToday, MonthlyRent)
INNER JOIN #Units u ON u.Ord = l.UnitOrd
INNER JOIN #Tenants t ON t.Ord = l.TenantOrd;

SELECT ROW_NUMBER() OVER (ORDER BY Id) AS Ord, UnitId, TenantId
INTO #ActiveLeases
FROM dbo.Leases
WHERE StartDate <= @Today
  AND (EndDate IS NULL OR EndDate >= @Today);

WITH Numbers AS
(
    SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
    FROM sys.all_objects
),
Base AS
(
    SELECT
        n,
        n % 20 AS Bucket,
        ((n - 1) % 18) + 1 AS LeaseOrd,
        CASE n % 3 WHEN 0 THEN N'Plomería' WHEN 1 THEN N'Electricidad' ELSE N'General' END AS Category,
        CASE n % 4 WHEN 0 THEN N'Baja' WHEN 1 THEN N'Media' WHEN 2 THEN N'Alta' ELSE N'Urgente' END AS Priority,
        CASE
            WHEN n % 20 <= 8  THEN N'Cerrada'
            WHEN n % 20 <= 11 THEN N'EnProgreso'
            WHEN n % 20 <= 14 THEN N'Asignada'
            WHEN n % 20 <= 17 THEN N'Abierta'
            ELSE N'Cancelada'
        END AS Status,
        DATEADD(MINUTE, -((2 + (n * 37) % 178) * 1440 + (n * 53) % 600), @Now) AS CreatedAt
    FROM Numbers
)
SELECT
    b.n,
    b.Status,
    b.Category,
    b.Priority,
    b.CreatedAt,
    l.UnitId,
    l.TenantId,
    CASE
        WHEN b.Status = N'Abierta' OR b.Bucket = 18 THEN NULL
        WHEN b.Category = N'Plomería' THEN (SELECT Id FROM #Technicians WHERE Ord = CASE WHEN b.n % 2 = 0 THEN 1 ELSE 4 END)
        WHEN b.Category = N'Electricidad' THEN (SELECT Id FROM #Technicians WHERE Ord = 2)
        ELSE (SELECT Id FROM #Technicians WHERE Ord = 3)
    END AS TechnicianId,
    CASE b.Category
        WHEN N'Plomería' THEN CHOOSE((b.n / 3) % 3 + 1, N'Fuga de agua debajo del lavabo de la cocina.', N'El inodoro no deja de correr agua.', N'Baja presión de agua en la regadera.')
        WHEN N'Electricidad' THEN CHOOSE((b.n / 3) % 3 + 1, N'Se bota el interruptor al encender el horno de microondas.', N'Contacto de la recámara principal sin corriente.', N'Las luces del pasillo parpadean constantemente.')
        ELSE CHOOSE((b.n / 3) % 3 + 1, N'La puerta principal no cierra correctamente.', N'Ventana de la sala con el vidrio estrellado.', N'Mancha de humedad en el techo del baño.')
    END AS Description,
    CASE b.Status WHEN N'Cerrada' THEN 1 + b.n % 3 WHEN N'EnProgreso' THEN 1 + b.n % 2 ELSE 0 END AS VisitCount,
    CASE
        WHEN b.Status <> N'Cerrada' THEN NULL
        WHEN (4 + (b.n * 13) % 160) * 60 < DATEDIFF(MINUTE, b.CreatedAt, @Now) - 60 THEN (4 + (b.n * 13) % 160) * 60
        ELSE DATEDIFF(MINUTE, b.CreatedAt, @Now) - 60
    END AS ResolutionMinutes,
    DATEDIFF(MINUTE, b.CreatedAt, @Now) AS AgeMinutes
INTO #Requests
FROM Base b
INNER JOIN #ActiveLeases l ON l.Ord = b.LeaseOrd;

CREATE TABLE #RequestMap (n INT NOT NULL, RequestId INT NOT NULL);

MERGE INTO dbo.MaintenanceRequests AS target
USING #Requests AS source
ON 1 = 0
WHEN NOT MATCHED THEN
    INSERT (UnitId, TenantId, TechnicianId, Category, Priority, Status, Description, CreatedAt, ClosedAt)
    VALUES
    (
        source.UnitId,
        source.TenantId,
        source.TechnicianId,
        source.Category,
        source.Priority,
        source.Status,
        source.Description,
        source.CreatedAt,
        CASE WHEN source.Status = N'Cerrada' THEN DATEADD(MINUTE, source.ResolutionMinutes, source.CreatedAt) END
    )
OUTPUT source.n, inserted.Id INTO #RequestMap (n, RequestId);

INSERT INTO dbo.Visits (MaintenanceRequestId, TechnicianId, VisitDate, Notes, Cost)
SELECT
    m.RequestId,
    r.TechnicianId,
    DATEADD(MINUTE, ISNULL(r.ResolutionMinutes, r.AgeMinutes) * k.k / (r.VisitCount + 1), r.CreatedAt),
    CHOOSE(k.k, N'Diagnóstico inicial del problema.', N'Reparación con cambio de piezas.', N'Revisión final y pruebas de funcionamiento.'),
    CASE
        WHEN (r.n + k.k) % 15 = 0 THEN 0
        ELSE CAST(150 + ((r.n * 97 + k.k * 41) % 2350) AS DECIMAL(12, 2))
    END
FROM #Requests r
INNER JOIN #RequestMap m ON m.n = r.n
CROSS JOIN (VALUES (1), (2), (3)) AS k (k)
WHERE k.k <= r.VisitCount;

DROP TABLE #RequestMap;
DROP TABLE #Requests;
DROP TABLE #ActiveLeases;
DROP TABLE #Technicians;
DROP TABLE #Tenants;
DROP TABLE #Units;
