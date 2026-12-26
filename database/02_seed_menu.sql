-- ============================================================================
-- Dosamania POS - Menu Seeding Script (Categories & Products)
-- ============================================================================
-- Target Database : DosamaniaDB
-- Prerequisite    : Run 01_init_database.sql first so database and tables exist.
--
-- Usage:
--   sqlcmd -S localhost\SQLEXPRESS -E -i database\02_seed_menu.sql
--   (Or execute inside SQL Server Management Studio.)
--
-- Notes:
--   - Idempotent: only inserts categories/products whose Ids do not yet exist,
--     so re-running preserves any price edits or custom items added via the UI.
-- ============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

USE [DosamaniaDB];
GO

BEGIN TRANSACTION;

-- ----------------------------------------------------------------------------
-- 1. Seed Categories (11 Categories)
-- ----------------------------------------------------------------------------
SET IDENTITY_INSERT [dbo].[Categories] ON;

MERGE [dbo].[Categories] AS target
USING (VALUES
    (1,  N'SPECIAL ITEMS',  1),
    (2,  N'FANCY DOSA',     2),
    (3,  N'MASALA DOSA',    3),
    (4,  N'PAPER DOSA',     4),
    (5,  N'PAV BHAJI',      5),
    (6,  N'SOUP',           6),
    (7,  N'RICE',           7),
    (8,  N'SURTI MYSORE',   8),
    (9,  N'CHINESE',        9),
    (10, N'COLD DRINKS',   10),
    (11, N'SALAD & PAPAD', 11)
) AS source ([Id], [Name], [SortOrder])
ON target.[Id] = source.[Id]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([Id], [Name], [SortOrder])
    VALUES (source.[Id], source.[Name], source.[SortOrder]);

SET IDENTITY_INSERT [dbo].[Categories] OFF;

-- ----------------------------------------------------------------------------
-- 2. Seed Products / Menu Items (82 Items)
-- ----------------------------------------------------------------------------
SET IDENTITY_INSERT [dbo].[Products] ON;

MERGE [dbo].[Products] AS target
USING (VALUES
    -- Category 1: SPECIAL ITEMS
    (1,  N'PATIYALA MYSORE',             CAST(250.00 AS DECIMAL(10,2)), 1,  CAST(1 AS BIT), NULL),
    (2,  N'HUNGAMA',                     CAST(250.00 AS DECIMAL(10,2)), 1,  CAST(1 AS BIT), NULL),
    (3,  N'RAJWADI MYSORE',              CAST(280.00 AS DECIMAL(10,2)), 1,  CAST(1 AS BIT), NULL),
    (4,  N'KAJU MYSORE',                 CAST(280.00 AS DECIMAL(10,2)), 1,  CAST(1 AS BIT), NULL),
    (5,  N'2-20 DOSA',                   CAST(280.00 AS DECIMAL(10,2)), 1,  CAST(1 AS BIT), NULL),
    (6,  N'MATKA DOSA',                  CAST(300.00 AS DECIMAL(10,2)), 1,  CAST(1 AS BIT), NULL),
    (7,  N'DOSAMANIA SPECIAL',           CAST(350.00 AS DECIMAL(10,2)), 1,  CAST(1 AS BIT), NULL),

    -- Category 2: FANCY DOSA
    (8,  N'PALAK PANEER DOSA',           CAST(160.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (9,  N'CHIENESE DOSA',               CAST(170.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (10, N'MAGGIE DOSA',                 CAST(170.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (11, N'JINI ROLL',                   CAST(180.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (12, N'DILKHUSH DOSA',               CAST(190.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (13, N'SPRING ROLL DOSA',            CAST(190.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (14, N'RAJA RANI DOSA',              CAST(200.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (15, N'CHIPS DOSA',                  CAST(200.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (16, N'KURKURE DOSA',                CAST(200.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (17, N'SP. CHEESE DABELI DOSA',      CAST(200.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (18, N'PIZZA DOSA',                  CAST(220.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (19, N'BURJ KHALIFA DOSA',           CAST(220.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (20, N'JETHALAL DOSA',               CAST(220.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (21, N'RAJWADI DOSA',                CAST(220.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),
    (22, N'CHEESE PANEER CHILLI DOSA',   CAST(230.00 AS DECIMAL(10,2)), 2,  CAST(1 AS BIT), NULL),

    -- Category 3: MASALA DOSA
    (23, N'MASALA PAPER',                CAST(90.00  AS DECIMAL(10,2)), 3,  CAST(1 AS BIT), NULL),
    (24, N'MASALA DOSA',                 CAST(110.00 AS DECIMAL(10,2)), 3,  CAST(1 AS BIT), NULL),
    (25, N'GARLIC MASALA DOSA',          CAST(120.00 AS DECIMAL(10,2)), 3,  CAST(1 AS BIT), NULL),
    (26, N'GREEN DOSA',                  CAST(130.00 AS DECIMAL(10,2)), 3,  CAST(1 AS BIT), NULL),
    (27, N'SWEETCORN DOSA',              CAST(130.00 AS DECIMAL(10,2)), 3,  CAST(1 AS BIT), NULL),
    (28, N'PANEER MASALA DOSA',          CAST(140.00 AS DECIMAL(10,2)), 3,  CAST(1 AS BIT), NULL),
    (29, N'CHEESE MASALA DOSA',          CAST(140.00 AS DECIMAL(10,2)), 3,  CAST(1 AS BIT), NULL),
    (30, N'SWEETCORN CHEESE MASALA DOSA',CAST(150.00 AS DECIMAL(10,2)), 3,  CAST(1 AS BIT), NULL),
    (31, N'PANEER CHEESE MASALA DOSA',   CAST(150.00 AS DECIMAL(10,2)), 3,  CAST(1 AS BIT), NULL),

    -- Category 4: PAPER DOSA
    (32, N'SADA PAPER',                  CAST(50.00  AS DECIMAL(10,2)), 4,  CAST(1 AS BIT), NULL),
    (33, N'NYLOAN PAPER',                CAST(60.00  AS DECIMAL(10,2)), 4,  CAST(1 AS BIT), NULL),
    (34, N'BABY PAPER',                  CAST(60.00  AS DECIMAL(10,2)), 4,  CAST(1 AS BIT), NULL),
    (35, N'GARLIC PAPER',                CAST(80.00  AS DECIMAL(10,2)), 4,  CAST(1 AS BIT), NULL),
    (36, N'PANEER PAPER',                CAST(80.00  AS DECIMAL(10,2)), 4,  CAST(1 AS BIT), NULL),
    (37, N'CHEESE PAPER',                CAST(100.00 AS DECIMAL(10,2)), 4,  CAST(1 AS BIT), NULL),
    (38, N'CHOCOLATE PAPER',             CAST(100.00 AS DECIMAL(10,2)), 4,  CAST(1 AS BIT), NULL),
    (39, N'LIMBUMARI PAPER',             CAST(100.00 AS DECIMAL(10,2)), 4,  CAST(1 AS BIT), NULL),
    (40, N'CHEESE CHOCOLATE PAPER',      CAST(110.00 AS DECIMAL(10,2)), 4,  CAST(1 AS BIT), NULL),
    (41, N'CHEESE GARLIC PAPER',         CAST(120.00 AS DECIMAL(10,2)), 4,  CAST(1 AS BIT), NULL),
    (42, N'MUKHVAS PAPER',               CAST(130.00 AS DECIMAL(10,2)), 4,  CAST(1 AS BIT), NULL),
    (43, N'CHATPATA PAPER',              CAST(150.00 AS DECIMAL(10,2)), 4,  CAST(1 AS BIT), NULL),

    -- Category 5: PAV BHAJI
    (44, N'BUTTER PAV BHAJI',            CAST(100.00 AS DECIMAL(10,2)), 5,  CAST(1 AS BIT), NULL),
    (45, N'PANEER PAV BHAJI',            CAST(120.00 AS DECIMAL(10,2)), 5,  CAST(1 AS BIT), NULL),
    (46, N'GREEN PAV BHAJI',             CAST(130.00 AS DECIMAL(10,2)), 5,  CAST(1 AS BIT), NULL),
    (47, N'CHEESE PAV BHAJI',            CAST(150.00 AS DECIMAL(10,2)), 5,  CAST(1 AS BIT), NULL),
    (48, N'PANEER TUKDA PAV BHAJI',      CAST(150.00 AS DECIMAL(10,2)), 5,  CAST(1 AS BIT), NULL),
    (49, N'EXTRA PAV',                   CAST(10.00  AS DECIMAL(10,2)), 5,  CAST(1 AS BIT), NULL),

    -- Category 6: SOUP
    (50, N'MANCHOW SOUP',                CAST(80.00  AS DECIMAL(10,2)), 6,  CAST(1 AS BIT), NULL),
    (51, N'LEMON CORIANDER',             CAST(80.00  AS DECIMAL(10,2)), 6,  CAST(1 AS BIT), NULL),
    (52, N'HOT AND SOUR',                CAST(80.00  AS DECIMAL(10,2)), 6,  CAST(1 AS BIT), NULL),
    (53, N'TOMATO SOUP',                 CAST(80.00  AS DECIMAL(10,2)), 6,  CAST(1 AS BIT), NULL),
    (54, N'NOODLE SOUP',                 CAST(80.00  AS DECIMAL(10,2)), 6,  CAST(1 AS BIT), NULL),

    -- Category 7: RICE
    (55, N'VEG. PULAV',                  CAST(140.00 AS DECIMAL(10,2)), 7,  CAST(1 AS BIT), NULL),
    (56, N'KASHMIRI PULAV',              CAST(160.00 AS DECIMAL(10,2)), 7,  CAST(1 AS BIT), NULL),
    (57, N'VEG. BIRYANI',                CAST(180.00 AS DECIMAL(10,2)), 7,  CAST(1 AS BIT), NULL),

    -- Category 8: SURTI MYSORE
    (58, N'MYSORE',                      CAST(130.00 AS DECIMAL(10,2)), 8,  CAST(1 AS BIT), NULL),
    (59, N'GREEN MYSORE',                CAST(140.00 AS DECIMAL(10,2)), 8,  CAST(1 AS BIT), NULL),
    (60, N'SWEETCORN MYSORE',            CAST(140.00 AS DECIMAL(10,2)), 8,  CAST(1 AS BIT), NULL),
    (61, N'SCHEZWAN MYSORE',             CAST(150.00 AS DECIMAL(10,2)), 8,  CAST(1 AS BIT), NULL),
    (62, N'CHEESE MYSORE',               CAST(150.00 AS DECIMAL(10,2)), 8,  CAST(1 AS BIT), NULL),
    (63, N'SWEETCORN CHEESE MYSORE',     CAST(150.00 AS DECIMAL(10,2)), 8,  CAST(1 AS BIT), NULL),
    (64, N'PANEER SURMA MYSORE',         CAST(160.00 AS DECIMAL(10,2)), 8,  CAST(1 AS BIT), NULL),
    (65, N'PANEER TUKDA MYSORE',         CAST(160.00 AS DECIMAL(10,2)), 8,  CAST(1 AS BIT), NULL),
    (66, N'GOTALA',                      CAST(200.00 AS DECIMAL(10,2)), 8,  CAST(1 AS BIT), NULL),
    (67, N'GREEN GOTALA',                CAST(220.00 AS DECIMAL(10,2)), 8,  CAST(1 AS BIT), NULL),

    -- Category 9: CHINESE
    (68, N'HALF MANCHURIAN',             CAST(90.00  AS DECIMAL(10,2)), 9,  CAST(1 AS BIT), NULL),
    (69, N'HALF CHINESE BHEL',           CAST(100.00 AS DECIMAL(10,2)), 9,  CAST(1 AS BIT), NULL),
    (70, N'MANCHURIAN GRAVY / DRY',      CAST(140.00 AS DECIMAL(10,2)), 9,  CAST(1 AS BIT), NULL),
    (71, N'CHINESE BHEL',                CAST(150.00 AS DECIMAL(10,2)), 9,  CAST(1 AS BIT), NULL),
    (72, N'HAKKA NOODLES',               CAST(150.00 AS DECIMAL(10,2)), 9,  CAST(1 AS BIT), NULL),
    (73, N'SCHEZWAN MANCHURIAN',         CAST(150.00 AS DECIMAL(10,2)), 9,  CAST(1 AS BIT), NULL),
    (74, N'SCHEZWAN NOODLES',            CAST(150.00 AS DECIMAL(10,2)), 9,  CAST(1 AS BIT), NULL),
    (75, N'BOMBE BHEL',                  CAST(160.00 AS DECIMAL(10,2)), 9,  CAST(1 AS BIT), NULL),
    (76, N'BOMBE CHEESE BHEL',           CAST(170.00 AS DECIMAL(10,2)), 9,  CAST(1 AS BIT), NULL),
    (77, N'PANEER CHILLI GRAVY',         CAST(180.00 AS DECIMAL(10,2)), 9,  CAST(1 AS BIT), NULL),
    (78, N'PANEER CHILLI DRY',           CAST(200.00 AS DECIMAL(10,2)), 9,  CAST(1 AS BIT), NULL),

    -- Category 10: COLD DRINKS
    (79, N'BUTTERMILK',                  CAST(15.00  AS DECIMAL(10,2)), 10, CAST(1 AS BIT), NULL),
    (80, N'COLD DRINKS',                 CAST(20.00  AS DECIMAL(10,2)), 10, CAST(1 AS BIT), NULL),

    -- Category 11: SALAD & PAPAD
    (81, N'PAPAD',                       CAST(20.00  AS DECIMAL(10,2)), 11, CAST(1 AS BIT), NULL),
    (82, N'SALAD',                       CAST(30.00  AS DECIMAL(10,2)), 11, CAST(1 AS BIT), NULL)
) AS source ([Id], [Name], [Price], [CategoryId], [IsActive], [ImageUrl])
ON target.[Id] = source.[Id]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([Id], [Name], [Price], [CategoryId], [IsActive], [ImageUrl])
    VALUES (source.[Id], source.[Name], source.[Price], source.[CategoryId], source.[IsActive], source.[ImageUrl]);

SET IDENTITY_INSERT [dbo].[Products] OFF;

COMMIT TRANSACTION;
PRINT N'Menu seed data (11 Categories and 82 Products) applied successfully.';
GO
