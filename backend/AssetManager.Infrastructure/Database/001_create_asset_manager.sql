IF DB_ID(N'AssetManager') IS NULL
BEGIN
    CREATE DATABASE AssetManager;
END
GO

USE AssetManager;
GO

IF OBJECT_ID(N'dbo.Assets', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Assets
    (
        Id INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Assets PRIMARY KEY,
        AssetCode NVARCHAR(8) NOT NULL,
        Name NVARCHAR(100) NOT NULL,
        Category NVARCHAR(20) NOT NULL,
        Location NVARCHAR(20) NOT NULL,
        Status NVARCHAR(20) NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Assets_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_Assets_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_Assets_AssetCode UNIQUE (AssetCode),
        CONSTRAINT CK_Assets_Category CHECK (Category IN (N'Display', N'Network', N'Compute', N'Sensor')),
        CONSTRAINT CK_Assets_Location CHECK (Location IN (N'Toronto', N'Vancouver', N'Montreal', N'Calgary')),
        -- InActive is the stored spelling.
        CONSTRAINT CK_Assets_Status CHECK (Status IN (N'Active', N'Maintenance', N'InActive'))
    );

    CREATE INDEX IX_Assets_Category ON dbo.Assets (Category);
    CREATE INDEX IX_Assets_Location ON dbo.Assets (Location);
    CREATE INDEX IX_Assets_Status ON dbo.Assets (Status);

    CREATE TABLE dbo.AuditLog
    (
        Id INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_AuditLog PRIMARY KEY,
        AssetId INT NOT NULL,
        Action NVARCHAR(20) NOT NULL,
        ChangedBy NVARCHAR(100) NOT NULL,
        Changes NVARCHAR(MAX) NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_AuditLog_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_AuditLog_Assets FOREIGN KEY (AssetId) REFERENCES dbo.Assets (Id),
        CONSTRAINT CK_AuditLog_Action CHECK (Action IN (N'CREATED', N'UPDATED'))
    );

    CREATE INDEX IX_AuditLog_AssetId_CreatedAt ON dbo.AuditLog (AssetId, CreatedAt);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Assets)
BEGIN
    INSERT INTO dbo.Assets (AssetCode, Name, Category, Location, Status, CreatedAt, UpdatedAt)
    VALUES
        (N'AST-1001', N'Lobby Display', N'Display', N'Toronto', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1002', N'Reception Screen', N'Display', N'Vancouver', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1003', N'Conference Display', N'Display', N'Montreal', N'Maintenance', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1004', N'Kiosk Screen', N'Display', N'Calgary', N'InActive', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1005', N'Floor Directory', N'Display', N'Toronto', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1006', N'Core Switch', N'Network', N'Toronto', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1007', N'Edge Router', N'Network', N'Vancouver', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1008', N'Access Point A', N'Network', N'Montreal', N'Maintenance', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1009', N'Access Point B', N'Network', N'Calgary', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1010', N'Firewall', N'Network', N'Toronto', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1011', N'Rack Server 1', N'Compute', N'Toronto', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1012', N'Rack Server 2', N'Compute', N'Vancouver', N'Maintenance', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1013', N'VM Host', N'Compute', N'Montreal', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1014', N'Backup Node', N'Compute', N'Calgary', N'InActive', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1015', N'Build Server', N'Compute', N'Toronto', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1016', N'Temp Sensor 1', N'Sensor', N'Toronto', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1017', N'Temp Sensor 2', N'Sensor', N'Vancouver', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1018', N'Door Sensor', N'Sensor', N'Montreal', N'Maintenance', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1019', N'Humidity Sensor', N'Sensor', N'Calgary', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1020', N'Motion Sensor', N'Sensor', N'Toronto', N'InActive', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1021', N'Warehouse Display', N'Display', N'Vancouver', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1022', N'Loading Dock Screen', N'Display', N'Calgary', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1023', N'Lab Switch', N'Network', N'Montreal', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1024', N'VPN Gateway', N'Network', N'Toronto', N'Maintenance', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1025', N'GPU Node', N'Compute', N'Vancouver', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1026', N'File Server', N'Compute', N'Montreal', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1027', N'Pressure Sensor', N'Sensor', N'Calgary', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1028', N'Badge Reader', N'Sensor', N'Toronto', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1029', N'Meeting Room Panel', N'Display', N'Montreal', N'InActive', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1030', N'Spare Switch', N'Network', N'Vancouver', N'InActive', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1031', N'Dev Workstation', N'Compute', N'Calgary', N'Maintenance', '2026-12-01T15:00:00', '2026-12-01T15:00:00'),
        (N'AST-1032', N'Lobby Sensor', N'Sensor', N'Montreal', N'Active', '2026-12-01T15:00:00', '2026-12-01T15:00:00');

    INSERT INTO dbo.AuditLog (AssetId, Action, ChangedBy, Changes, CreatedAt)
    SELECT
        a.Id,
        N'CREATED',
        N'demo.user',
        CONCAT(
            N'{"assetCode":"', a.AssetCode,
            N'","name":"', a.Name,
            N'","category":"', a.Category,
            N'","location":"', a.Location,
            N'","status":"', a.Status,
            N'"}'),
        a.CreatedAt
    FROM dbo.Assets AS a;

    -- Demo row: open History on AST-1001 to show CREATED, then this status change.
    UPDATE dbo.Assets
    SET Status = N'Maintenance',
        UpdatedAt = '2026-12-01T17:00:00'
    WHERE AssetCode = N'AST-1001';

    INSERT INTO dbo.AuditLog (AssetId, Action, ChangedBy, Changes, CreatedAt)
    SELECT
        Id,
        N'UPDATED',
        N'demo.user',
        N'[{"field":"status","oldValue":"Active","newValue":"Maintenance"}]',
        '2026-12-01T17:00:00'
    FROM dbo.Assets
    WHERE AssetCode = N'AST-1001';
END
GO
