-- ============================================================================
-- Dosamania POS - Database Initialization & Initial Data Seed Script
-- ============================================================================
-- Target Engine : Microsoft SQL Server (SQLEXPRESS / LocalDB / SQL Server)
-- Database Name : DosamaniaDB
--
-- Usage on a new machine:
--   1. Run this script first:  sqlcmd -S localhost\SQLEXPRESS -E -i database\01_init_database.sql
--   2. Run menu seed script:   sqlcmd -S localhost\SQLEXPRESS -E -i database\02_seed_menu.sql
--   (Or execute both files in order inside SQL Server Management Studio.)
-- ============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ----------------------------------------------------------------------------
-- 1. Create Database (if it does not already exist)
-- ----------------------------------------------------------------------------
IF DB_ID(N'DosamaniaDB') IS NULL
BEGIN
    CREATE DATABASE [DosamaniaDB];
    PRINT N'Database [DosamaniaDB] created.';
END
ELSE
BEGIN
    PRINT N'Database [DosamaniaDB] already exists.';
END
GO

USE [DosamaniaDB];
GO

-- ----------------------------------------------------------------------------
-- 2. Create Schema Tables
-- ----------------------------------------------------------------------------

-- EF Core Migrations History table (keeps Program.cs db.Database.Migrate() in sync)
IF OBJECT_ID(N'[dbo].[__EFMigrationsHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[__EFMigrationsHistory] (
        [MigrationId]    NVARCHAR(150) NOT NULL,
        [ProductVersion] NVARCHAR(32)  NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END
GO

-- Categories
IF OBJECT_ID(N'[dbo].[Categories]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Categories] (
        [Id]        INT           IDENTITY(1,1) NOT NULL,
        [Name]      NVARCHAR(MAX) NOT NULL,
        [SortOrder] INT           NOT NULL,
        CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
    );
END
GO

-- DiningTables
IF OBJECT_ID(N'[dbo].[DiningTables]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DiningTables] (
        [Id]     INT           IDENTITY(1,1) NOT NULL,
        [Name]   NVARCHAR(MAX) NOT NULL,
        [Status] NVARCHAR(MAX) NOT NULL,
        CONSTRAINT [PK_DiningTables] PRIMARY KEY ([Id])
    );
END
GO

-- Expenses
IF OBJECT_ID(N'[dbo].[Expenses]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Expenses] (
        [Id]          INT            IDENTITY(1,1) NOT NULL,
        [Description] NVARCHAR(MAX)  NOT NULL,
        [Amount]      DECIMAL(10, 2) NOT NULL,
        [Date]        DATETIME2      NOT NULL,
        [CreatedAt]   DATETIME2      NOT NULL,
        CONSTRAINT [PK_Expenses] PRIMARY KEY ([Id])
    );
END
GO

-- Products
IF OBJECT_ID(N'[dbo].[Products]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Products] (
        [Id]         INT            IDENTITY(1,1) NOT NULL,
        [Name]       NVARCHAR(MAX)  NOT NULL,
        [Price]      DECIMAL(10, 2) NOT NULL,
        [CategoryId] INT            NOT NULL,
        [IsActive]   BIT            NOT NULL,
        [ImageUrl]   NVARCHAR(MAX)  NULL,
        CONSTRAINT [PK_Products] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Products_Categories_CategoryId]
            FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[Categories] ([Id]) ON DELETE NO ACTION
    );

    CREATE INDEX [IX_Products_CategoryId] ON [dbo].[Products] ([CategoryId]);
END
GO

-- Orders
IF OBJECT_ID(N'[dbo].[Orders]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Orders] (
        [Id]            INT           IDENTITY(1,1) NOT NULL,
        [DiningTableId] INT           NULL,
        [Status]        NVARCHAR(450) NOT NULL,
        [CreatedAt]     DATETIME2     NOT NULL,
        [UpdatedAt]     DATETIME2     NULL,
        [CustomerName]  NVARCHAR(MAX) NULL,
        CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Orders_DiningTables_DiningTableId]
            FOREIGN KEY ([DiningTableId]) REFERENCES [dbo].[DiningTables] ([Id]) ON DELETE SET NULL
    );

    CREATE INDEX [IX_Orders_CreatedAt]     ON [dbo].[Orders] ([CreatedAt]);
    CREATE INDEX [IX_Orders_DiningTableId] ON [dbo].[Orders] ([DiningTableId]);
    CREATE INDEX [IX_Orders_Status]        ON [dbo].[Orders] ([Status]);
END
GO

-- Bills
IF OBJECT_ID(N'[dbo].[Bills]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Bills] (
        [Id]             INT            IDENTITY(1,1) NOT NULL,
        [OrderId]        INT            NOT NULL,
        [DiningTableId]  INT            NULL,
        [Subtotal]       DECIMAL(10, 2) NOT NULL,
        [Tax]            DECIMAL(10, 2) NOT NULL,
        [TotalAmount]    DECIMAL(10, 2) NOT NULL,
        [IsPaid]         BIT            NOT NULL,
        [PaymentMethod]  NVARCHAR(MAX)  NULL,
        [AmountReceived] DECIMAL(10, 2) NULL,
        [PaidAt]         DATETIME2      NULL,
        [CreatedAt]      DATETIME2      NOT NULL,
        CONSTRAINT [PK_Bills] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Bills_DiningTables_DiningTableId]
            FOREIGN KEY ([DiningTableId]) REFERENCES [dbo].[DiningTables] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_Bills_Orders_OrderId]
            FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_Bills_CreatedAt]         ON [dbo].[Bills] ([CreatedAt]);
    CREATE INDEX [IX_Bills_DiningTableId]     ON [dbo].[Bills] ([DiningTableId]);
    CREATE INDEX [IX_Bills_IsPaid]            ON [dbo].[Bills] ([IsPaid]);
    CREATE UNIQUE INDEX [IX_Bills_OrderId]    ON [dbo].[Bills] ([OrderId]);
END
GO

-- OrderItems
IF OBJECT_ID(N'[dbo].[OrderItems]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[OrderItems] (
        [Id]                INT            IDENTITY(1,1) NOT NULL,
        [OrderId]           INT            NOT NULL,
        [ProductId]         INT            NULL,
        [CustomName]        NVARCHAR(200)  NULL,
        [Quantity]          INT            NOT NULL,
        [UnitPrice]         DECIMAL(10, 2) NOT NULL,
        [Note]              NVARCHAR(MAX)  NULL,
        [CreatedAt]         DATETIME2      NOT NULL,
        [IsParcel]          BIT            NOT NULL CONSTRAINT [DF_OrderItems_IsParcel] DEFAULT CAST(0 AS BIT),
        [DeliveredQuantity] INT            NOT NULL CONSTRAINT [DF_OrderItems_DeliveredQuantity] DEFAULT 0,
        CONSTRAINT [PK_OrderItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrderItems_Orders_OrderId]
            FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_OrderItems_Products_ProductId]
            FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products] ([Id]) ON DELETE NO ACTION
    );

    CREATE INDEX [IX_OrderItems_OrderId]   ON [dbo].[OrderItems] ([OrderId]);
    CREATE INDEX [IX_OrderItems_ProductId] ON [dbo].[OrderItems] ([ProductId]);
END
GO

-- Users
IF OBJECT_ID(N'[dbo].[Users]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Users] (
        [Id]          INT           IDENTITY(1,1) NOT NULL,
        [Username]    NVARCHAR(450) NOT NULL,
        [Password]    NVARCHAR(MAX) NOT NULL,
        [Role]        NVARCHAR(MAX) NOT NULL,
        [IsActive]    BIT           NOT NULL,
        [CreatedAt]   DATETIME2     NOT NULL,
        [LastLoginAt] DATETIME2     NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );

    CREATE UNIQUE INDEX [IX_Users_Username] ON [dbo].[Users] ([Username]);
END
GO

-- UpiQrCodes
IF OBJECT_ID(N'[dbo].[UpiQrCodes]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[UpiQrCodes] (
        [Id]         INT           IDENTITY(1,1) NOT NULL,
        [Name]       NVARCHAR(120) NOT NULL,
        [ImageUrl]   NVARCHAR(MAX) NOT NULL,
        [IsActive]   BIT           NOT NULL,
        [IsSelected] BIT           NOT NULL,
        [CreatedAt]  DATETIME2     NOT NULL,
        [UpdatedAt]  DATETIME2     NOT NULL,
        CONSTRAINT [PK_UpiQrCodes] PRIMARY KEY ([Id])
    );

    CREATE INDEX [IX_UpiQrCodes_IsActive]   ON [dbo].[UpiQrCodes] ([IsActive]);
    CREATE INDEX [IX_UpiQrCodes_IsSelected] ON [dbo].[UpiQrCodes] ([IsSelected]);
END
GO

-- ----------------------------------------------------------------------------
-- 3. Record EF Core Migrations History
-- ----------------------------------------------------------------------------
MERGE [dbo].[__EFMigrationsHistory] AS target
USING (VALUES
    (N'20260905044134_InitialCreate',                  N'10.0.11'),
    (N'20260921170709_AddIsParcelToOrderItem',         N'10.0.11'),
    (N'20260922033629_AddImageUrlToProduct',           N'10.0.11'),
    (N'20261125120000_AddCustomerNameToOrder',         N'10.0.11'),
    (N'20261128063521_AddDeliveredQuantityToOrderItem',N'10.0.11'),
    (N'20261128084131_AddUsersAndSeedSuperAdmin',      N'10.0.11'),
    (N'20261211160914_StorePlainTextPassword',         N'10.0.11'),
    (N'20261211174732_AddUpiQrCodes',                  N'10.0.11'),
    (N'20261220044134_AddCustomOrderItem',             N'10.0.11')
) AS source ([MigrationId], [ProductVersion])
ON target.[MigrationId] = source.[MigrationId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([MigrationId], [ProductVersion])
    VALUES (source.[MigrationId], source.[ProductVersion]);
GO

-- ----------------------------------------------------------------------------
-- 4. Seed Initial Data (Dining Tables & Users)
-- ----------------------------------------------------------------------------
BEGIN TRANSACTION;

-- 4a. Seed DiningTables (Table 01 - Table 14)
SET IDENTITY_INSERT [dbo].[DiningTables] ON;

MERGE [dbo].[DiningTables] AS target
USING (VALUES
    (1,  N'Table 01', N'Free'),
    (2,  N'Table 02', N'Free'),
    (3,  N'Table 03', N'Free'),
    (4,  N'Table 04', N'Free'),
    (5,  N'Table 05', N'Free'),
    (6,  N'Table 06', N'Free'),
    (7,  N'Table 07', N'Free'),
    (8,  N'Table 08', N'Free'),
    (9,  N'Table 09', N'Free'),
    (10, N'Table 10', N'Free'),
    (11, N'Table 11', N'Free'),
    (12, N'Table 12', N'Free'),
    (13, N'Table 13', N'Free'),
    (14, N'Table 14', N'Free')
) AS source ([Id], [Name], [Status])
ON target.[Id] = source.[Id]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([Id], [Name], [Status])
    VALUES (source.[Id], source.[Name], source.[Status]);

SET IDENTITY_INSERT [dbo].[DiningTables] OFF;

-- 4b. Seed Initial Users (SuperAdmin + starter Cashier & Captain accounts)
--     Note: Change default passwords after first login in /users.
IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Username] = N'Krips@Dosamania')
BEGIN
    IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Id] = 1)
    BEGIN
        SET IDENTITY_INSERT [dbo].[Users] ON;
        INSERT INTO [dbo].[Users] ([Id], [Username], [Password], [Role], [IsActive], [CreatedAt], [LastLoginAt])
        VALUES (1, N'Krips@Dosamania', N'9925133638', N'SuperAdmin', CAST(1 AS BIT), '2026-01-01T00:00:00', NULL);
        SET IDENTITY_INSERT [dbo].[Users] OFF;
    END
    ELSE
    BEGIN
        INSERT INTO [dbo].[Users] ([Username], [Password], [Role], [IsActive], [CreatedAt], [LastLoginAt])
        VALUES (N'Krips@Dosamania', N'9925133638', N'SuperAdmin', CAST(1 AS BIT), '2026-01-01T00:00:00', NULL);
    END
END

IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Username] = N'cashier1')
BEGIN
    INSERT INTO [dbo].[Users] ([Username], [Password], [Role], [IsActive], [CreatedAt], [LastLoginAt])
    VALUES (N'cashier1', N'cash123', N'Cashier', CAST(1 AS BIT), SYSUTCDATETIME(), NULL);
END

IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Username] = N'captain1')
BEGIN
    INSERT INTO [dbo].[Users] ([Username], [Password], [Role], [IsActive], [CreatedAt], [LastLoginAt])
    VALUES (N'captain1', N'cap123', N'Captain', CAST(1 AS BIT), SYSUTCDATETIME(), NULL);
END

COMMIT TRANSACTION;
PRINT N'Database schema and initial seed data (Tables & Users) applied successfully.';
GO
