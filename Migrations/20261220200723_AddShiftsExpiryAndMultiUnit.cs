using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProductsApi.Migrations;

/// <inheritdoc />
public partial class _20261220200723_AddShiftsExpiryAndMultiUnit : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "ExpiryDate",
            table: "Products",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "SecondaryUnitFactor",
            table: "Products",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SecondaryUnitName",
            table: "Products",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "SecondaryUnitPrice",
            table: "Products",
            type: "decimal(18,2)",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "UnitName",
            table: "Products",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.Sql("EXEC(N'UPDATE Products SET UnitName = N''حبة'' WHERE UnitName IS NULL;');");

        migrationBuilder.CreateTable(
            name: "CashShifts",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StoreId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                UserName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OpenedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                IsOpen = table.Column<bool>(type: "bit", nullable: false),
                OpeningBalance = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                CashSalesTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                CreditSalesTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                CashRefundsTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                CustomerPaymentsTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                ExpensesTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                ExpectedCash = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                ActualCash = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                Difference = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                Notes = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CashShifts", x => x.Id);
                table.ForeignKey(
                    name: "FK_CashShifts_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CashShifts_Stores_StoreId",
                    column: x => x.StoreId,
                    principalTable: "Stores",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CashShifts_StoreId_UserId_IsOpen",
            table: "CashShifts",
            columns: new[] { "StoreId", "UserId", "IsOpen" });

        migrationBuilder.CreateIndex(
            name: "IX_CashShifts_UserId",
            table: "CashShifts",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CashShifts");

        migrationBuilder.DropColumn(
            name: "ExpiryDate",
            table: "Products");

        migrationBuilder.DropColumn(
            name: "SecondaryUnitFactor",
            table: "Products");

        migrationBuilder.DropColumn(
            name: "SecondaryUnitName",
            table: "Products");

        migrationBuilder.DropColumn(
            name: "SecondaryUnitPrice",
            table: "Products");

        migrationBuilder.DropColumn(
            name: "UnitName",
            table: "Products");
    }
}
