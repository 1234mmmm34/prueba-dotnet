CREATE TABLE dbo.Properties
(
    Id      INT IDENTITY(1,1) NOT NULL,
    Name    NVARCHAR(150)     NOT NULL,
    Address NVARCHAR(250)     NOT NULL,
    City    NVARCHAR(100)     NOT NULL,
    CONSTRAINT PK_Properties PRIMARY KEY (Id)
);

CREATE TABLE dbo.Units
(
    Id         INT IDENTITY(1,1) NOT NULL,
    PropertyId INT               NOT NULL,
    Number     NVARCHAR(20)      NOT NULL,
    Floor      INT               NOT NULL,
    Type       NVARCHAR(20)      NOT NULL,
    CONSTRAINT PK_Units PRIMARY KEY (Id),
    CONSTRAINT FK_Units_Properties FOREIGN KEY (PropertyId) REFERENCES dbo.Properties (Id),
    CONSTRAINT UQ_Units_PropertyId_Number UNIQUE (PropertyId, Number),
    CONSTRAINT CK_Units_Type CHECK (Type IN (N'Departamento', N'Local'))
);

CREATE TABLE dbo.Tenants
(
    Id       INT IDENTITY(1,1) NOT NULL,
    FullName NVARCHAR(150)     NOT NULL,
    Email    NVARCHAR(200)     NOT NULL,
    Phone    VARCHAR(20)       NOT NULL,
    CONSTRAINT PK_Tenants PRIMARY KEY (Id),
    CONSTRAINT UQ_Tenants_Email UNIQUE (Email)
);

CREATE TABLE dbo.Leases
(
    Id          INT IDENTITY(1,1) NOT NULL,
    UnitId      INT               NOT NULL,
    TenantId    INT               NOT NULL,
    StartDate   DATE              NOT NULL,
    EndDate     DATE              NULL,
    MonthlyRent DECIMAL(12,2)     NOT NULL,
    CONSTRAINT PK_Leases PRIMARY KEY (Id),
    CONSTRAINT FK_Leases_Units FOREIGN KEY (UnitId) REFERENCES dbo.Units (Id),
    CONSTRAINT FK_Leases_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (Id),
    CONSTRAINT CK_Leases_Dates CHECK (EndDate IS NULL OR EndDate >= StartDate),
    CONSTRAINT CK_Leases_MonthlyRent CHECK (MonthlyRent > 0)
);

CREATE TABLE dbo.Technicians
(
    Id        INT IDENTITY(1,1) NOT NULL,
    FullName  NVARCHAR(150)     NOT NULL,
    Specialty NVARCHAR(20)      NOT NULL,
    IsActive  BIT               NOT NULL CONSTRAINT DF_Technicians_IsActive DEFAULT (1),
    CONSTRAINT PK_Technicians PRIMARY KEY (Id),
    CONSTRAINT CK_Technicians_Specialty CHECK (Specialty IN (N'Plomería', N'Electricidad', N'General'))
);

CREATE TABLE dbo.MaintenanceRequests
(
    Id           INT IDENTITY(1,1) NOT NULL,
    UnitId       INT               NOT NULL,
    TenantId     INT               NOT NULL,
    TechnicianId INT               NULL,
    Category     NVARCHAR(20)      NOT NULL,
    Priority     NVARCHAR(10)      NOT NULL,
    Status       NVARCHAR(15)      NOT NULL CONSTRAINT DF_MaintenanceRequests_Status DEFAULT (N'Abierta'),
    Description  NVARCHAR(1000)    NOT NULL,
    CreatedAt    DATETIME2         NOT NULL CONSTRAINT DF_MaintenanceRequests_CreatedAt DEFAULT (SYSUTCDATETIME()),
    ClosedAt     DATETIME2         NULL,
    CONSTRAINT PK_MaintenanceRequests PRIMARY KEY (Id),
    CONSTRAINT FK_MaintenanceRequests_Units FOREIGN KEY (UnitId) REFERENCES dbo.Units (Id),
    CONSTRAINT FK_MaintenanceRequests_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (Id),
    CONSTRAINT FK_MaintenanceRequests_Technicians FOREIGN KEY (TechnicianId) REFERENCES dbo.Technicians (Id),
    CONSTRAINT CK_MaintenanceRequests_Category CHECK (Category IN (N'Plomería', N'Electricidad', N'General')),
    CONSTRAINT CK_MaintenanceRequests_Priority CHECK (Priority IN (N'Baja', N'Media', N'Alta', N'Urgente')),
    CONSTRAINT CK_MaintenanceRequests_Status CHECK (Status IN (N'Abierta', N'Asignada', N'EnProgreso', N'Cerrada', N'Cancelada')),
    CONSTRAINT CK_MaintenanceRequests_ClosedAt CHECK ((Status = N'Cerrada' AND ClosedAt IS NOT NULL) OR (Status <> N'Cerrada' AND ClosedAt IS NULL)),
    CONSTRAINT CK_MaintenanceRequests_ClosedAfterCreated CHECK (ClosedAt IS NULL OR ClosedAt >= CreatedAt),
    CONSTRAINT CK_MaintenanceRequests_Technician CHECK (Status NOT IN (N'Asignada', N'EnProgreso', N'Cerrada') OR TechnicianId IS NOT NULL)
);

CREATE TABLE dbo.Visits
(
    Id                   INT IDENTITY(1,1) NOT NULL,
    MaintenanceRequestId INT               NOT NULL,
    TechnicianId         INT               NOT NULL,
    VisitDate            DATETIME2         NOT NULL,
    Notes                NVARCHAR(1000)    NULL,
    Cost                 DECIMAL(12,2)     NOT NULL,
    CONSTRAINT PK_Visits PRIMARY KEY (Id),
    CONSTRAINT FK_Visits_MaintenanceRequests FOREIGN KEY (MaintenanceRequestId) REFERENCES dbo.MaintenanceRequests (Id),
    CONSTRAINT FK_Visits_Technicians FOREIGN KEY (TechnicianId) REFERENCES dbo.Technicians (Id),
    CONSTRAINT CK_Visits_Cost CHECK (Cost >= 0)
);

CREATE INDEX IX_Leases_UnitId_StartDate ON dbo.Leases (UnitId, StartDate) INCLUDE (EndDate, TenantId);
CREATE INDEX IX_Leases_TenantId ON dbo.Leases (TenantId);

CREATE INDEX IX_MaintenanceRequests_Status_CreatedAt ON dbo.MaintenanceRequests (Status, CreatedAt);
CREATE INDEX IX_MaintenanceRequests_CreatedAt ON dbo.MaintenanceRequests (CreatedAt);
CREATE INDEX IX_MaintenanceRequests_UnitId ON dbo.MaintenanceRequests (UnitId) INCLUDE (Status, CreatedAt, ClosedAt);
CREATE INDEX IX_MaintenanceRequests_TenantId ON dbo.MaintenanceRequests (TenantId);
CREATE INDEX IX_MaintenanceRequests_TechnicianId_Status ON dbo.MaintenanceRequests (TechnicianId, Status);

CREATE INDEX IX_Visits_MaintenanceRequestId ON dbo.Visits (MaintenanceRequestId) INCLUDE (Cost);
CREATE INDEX IX_Visits_TechnicianId_VisitDate ON dbo.Visits (TechnicianId, VisitDate) INCLUDE (Cost);
