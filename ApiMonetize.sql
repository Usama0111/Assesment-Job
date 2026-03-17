/* 1) Create database (if not exists) */
IF DB_ID(N'apiMonetize') IS NULL
BEGIN
    CREATE DATABASE apiMonetize;
END
GO

USE apiMonetize;
GO

/* 2) Create Tiers table */
IF OBJECT_ID(N'dbo.Tiers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Tiers
    (
        Id                INT            IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Name              NVARCHAR(50)   NOT NULL,
        MonthlyQuota      INT            NOT NULL,
        RateLimitPerSecond INT           NOT NULL,
        MonthlyPrice      DECIMAL(18,2)  NOT NULL,
        IsActive          BIT            NOT NULL CONSTRAINT DF_Tiers_IsActive DEFAULT (1)
    );

    /* Seed Free and Pro tiers */
    INSERT INTO dbo.Tiers (Name, MonthlyQuota, RateLimitPerSecond, MonthlyPrice, IsActive)
    VALUES
        (N'Free', 100,      2,   0.00, 1),
        (N'Pro',  100000,  10,  50.00, 1);
END
GO

/* 3) Create Customers table */
IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Customers
    (
        Id        UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Customers PRIMARY KEY,
        Name      NVARCHAR(100)    NOT NULL,
        ApiKey    NVARCHAR(128)    NOT NULL,
        Email     NVARCHAR(256)    NULL,
        TierId    INT              NOT NULL,
        IsActive  BIT              NOT NULL CONSTRAINT DF_Customers_IsActive DEFAULT (1),

        CONSTRAINT FK_Customers_Tiers
            FOREIGN KEY (TierId) REFERENCES dbo.Tiers(Id)
    );

    CREATE UNIQUE INDEX IX_Customers_ApiKey ON dbo.Customers(ApiKey);
END
GO

/* 4) Create ApiUsageLogs table */
IF OBJECT_ID(N'dbo.ApiUsageLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ApiUsageLogs
    (
        Id            BIGINT           IDENTITY(1,1) NOT NULL CONSTRAINT PK_ApiUsageLogs PRIMARY KEY,
        CustomerId    UNIQUEIDENTIFIER NOT NULL,
        UserId        NVARCHAR(100)    NULL,
        Endpoint      NVARCHAR(200)    NOT NULL,
        TimestampUtc  DATETIME2(3)     NOT NULL,

        CONSTRAINT FK_ApiUsageLogs_Customers
            FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id)
    );

    CREATE INDEX IX_ApiUsageLogs_Customer_Timestamp
        ON dbo.ApiUsageLogs(CustomerId, TimestampUtc);
END
GO

/* 5) Create MonthlyUsageSummaries table */
IF OBJECT_ID(N'dbo.MonthlyUsageSummaries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MonthlyUsageSummaries
    (
        Id             BIGINT           IDENTITY(1,1) NOT NULL CONSTRAINT PK_MonthlyUsageSummaries PRIMARY KEY,
        CustomerId     UNIQUEIDENTIFIER NOT NULL,
        MonthUtc       DATETIME2(0)     NOT NULL,
        Endpoint       NVARCHAR(200)    NOT NULL,
        TotalRequests  INT              NOT NULL,
        TierName       NVARCHAR(50)     NOT NULL,
        MonthlyPrice   DECIMAL(18,2)    NOT NULL,
        CalculatedCost DECIMAL(18,2)    NOT NULL,

        CONSTRAINT FK_MonthlyUsageSummaries_Customers
            FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id)
    );

    CREATE UNIQUE INDEX IX_MonthlyUsageSummaries_Unique
        ON dbo.MonthlyUsageSummaries(CustomerId, MonthUtc, Endpoint);
END
GO

/* 6) OPTIONAL: Insert a demo customer for testing */

IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE ApiKey = N'my-free-api-key')
BEGIN
    DECLARE @FreeTierId INT;

    SELECT @FreeTierId = Id
    FROM dbo.Tiers
    WHERE Name = N'Free';

    IF @FreeTierId IS NOT NULL
    BEGIN
        INSERT INTO dbo.Customers (Id, Name, ApiKey, Email, TierId, IsActive)
        VALUES (NEWID(), N'Test Customer Free', N'my-free-api-key', N'testcustomer@gmail.com', @FreeTierId, 1);
    END
END
GO


select * from Customers
select * from ApiUsageLogs


-- Per-call logs
SELECT TOP 50 * FROM ApiUsageLogs
ORDER BY Id DESC;

-- Monthly summaries (background job aggregates periodically)
SELECT TOP 50 * FROM MonthlyUsageSummaries
ORDER BY Id DESC;

select * from Tiers
