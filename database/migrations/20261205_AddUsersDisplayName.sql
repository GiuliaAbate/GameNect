-- Aggiunge il nome visualizzato mantenendo i dati degli account esistenti.
-- Eseguire una sola volta sul database GameNect prima di rifare lo scaffolding.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Users', N'DisplayName') IS NULL
BEGIN
    ALTER TABLE [dbo].[Users]
        ADD [DisplayName] NVARCHAR(50) NULL;

    UPDATE [dbo].[Users]
        SET [DisplayName] = [Username]
        WHERE [DisplayName] IS NULL;

    ALTER TABLE [dbo].[Users]
        ALTER COLUMN [DisplayName] NVARCHAR(50) NOT NULL;
END;

COMMIT TRANSACTION;
