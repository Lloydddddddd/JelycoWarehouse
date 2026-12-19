BEGIN TRANSACTION;
GO


                IF COL_LENGTH('dbo.WarehouseReleases', 'IsVoided') IS NULL
                    ALTER TABLE [dbo].[WarehouseReleases]
                    ADD [IsVoided] bit NOT NULL DEFAULT (0);

                IF COL_LENGTH('dbo.WarehouseReleases', 'VoidReason') IS NULL
                    ALTER TABLE [dbo].[WarehouseReleases]
                    ADD [VoidReason] nvarchar(500) NULL;

                IF COL_LENGTH('dbo.WarehouseReleases', 'VoidedAt') IS NULL
                    ALTER TABLE [dbo].[WarehouseReleases]
                    ADD [VoidedAt] datetime2 NULL;
            
GO


                IF COL_LENGTH('dbo.SupplierDeliveries', 'IsVoided') IS NULL
                    ALTER TABLE [dbo].[SupplierDeliveries]
                    ADD [IsVoided] bit NOT NULL DEFAULT (0);

                IF COL_LENGTH('dbo.SupplierDeliveries', 'VoidReason') IS NULL
                    ALTER TABLE [dbo].[SupplierDeliveries]
                    ADD [VoidReason] nvarchar(500) NULL;

                IF COL_LENGTH('dbo.SupplierDeliveries', 'VoidedAt') IS NULL
                    ALTER TABLE [dbo].[SupplierDeliveries]
                    ADD [VoidedAt] datetime2 NULL;
            
GO

ALTER TABLE [Transactions] ADD [RecordedByUserId] nvarchar(450) NULL;
GO

CREATE INDEX [IX_Transactions_RecordedByUserId] ON [Transactions] ([RecordedByUserId]);
GO

ALTER TABLE [Transactions] ADD CONSTRAINT [FK_Transactions_AspNetUsers_RecordedByUserId] FOREIGN KEY ([RecordedByUserId]) REFERENCES [AspNetUsers] ([Id]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261219095303_AddTransactionRecordedBy', N'8.0.28');
GO

COMMIT;
GO

