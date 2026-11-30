-- Vadim_Dyl_381073705: отображение точки продаж на витрине.
-- 0 — везде (шапка + вкладка «Наличие»)
-- 1 — только в шапке
-- 2 — только в наличии
IF COL_LENGTH('Catalog.Warehouse', 'ShowIn') IS NULL
BEGIN
    ALTER TABLE [Catalog].[Warehouse]
        ADD [ShowIn] tinyint NOT NULL CONSTRAINT [DF_Warehouse_ShowIn] DEFAULT (0);
END
GO
