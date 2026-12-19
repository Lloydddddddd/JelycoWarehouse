
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JelycoWarehouse.Migrations
{
    public partial class AddTransactionRecordedBy : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Reconcile existing WarehouseReleases columns.
            migrationBuilder.Sql(@"
                IF COL_LENGTH('dbo.WarehouseReleases', 'IsVoided') IS NULL
                    ALTER TABLE [dbo].[WarehouseReleases]
                    ADD [IsVoided] bit NOT NULL DEFAULT (0);

                IF COL_LENGTH('dbo.WarehouseReleases', 'VoidReason') IS NULL
                    ALTER TABLE [dbo].[WarehouseReleases]
                    ADD [VoidReason] nvarchar(500) NULL;

                IF COL_LENGTH('dbo.WarehouseReleases', 'VoidedAt') IS NULL
                    ALTER TABLE [dbo].[WarehouseReleases]
                    ADD [VoidedAt] datetime2 NULL;
            ");

            // Reconcile existing SupplierDeliveries columns.
            migrationBuilder.Sql(@"
                IF COL_LENGTH('dbo.SupplierDeliveries', 'IsVoided') IS NULL
                    ALTER TABLE [dbo].[SupplierDeliveries]
                    ADD [IsVoided] bit NOT NULL DEFAULT (0);

                IF COL_LENGTH('dbo.SupplierDeliveries', 'VoidReason') IS NULL
                    ALTER TABLE [dbo].[SupplierDeliveries]
                    ADD [VoidReason] nvarchar(500) NULL;

                IF COL_LENGTH('dbo.SupplierDeliveries', 'VoidedAt') IS NULL
                    ALTER TABLE [dbo].[SupplierDeliveries]
                    ADD [VoidedAt] datetime2 NULL;
            ");

            // Add transaction recorder attribution.
            migrationBuilder.AddColumn<string>(
                name: "RecordedByUserId",
                table: "Transactions",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_RecordedByUserId",
                table: "Transactions",
                column: "RecordedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_AspNetUsers_RecordedByUserId",
                table: "Transactions",
                column: "RecordedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_AspNetUsers_RecordedByUserId",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_RecordedByUserId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "RecordedByUserId",
                table: "Transactions");

            // Intentionally preserve the voiding columns.
            // They existed in production before this migration.
        }
    }
}
