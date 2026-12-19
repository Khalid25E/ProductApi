using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProductsApi.Migrations;

/// <inheritdoc />
public partial class _20261219172720_AddAccountsPurchasesExpensesAndDebts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsPaid",
            table: "Invoices",
            type: "bit",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "PaidAt",
            table: "Invoices",
            type: "datetime2",
            nullable: true);

        migrationBuilder.Sql("EXEC(N'UPDATE Invoices SET IsPaid = 0, PaidAt = NULL WHERE PaymentMethod = ''Credit'';');");
        migrationBuilder.Sql("EXEC(N'UPDATE Invoices SET PaidAt = CreatedAt WHERE IsPaid = 1 AND PaidAt IS NULL;');");

        migrationBuilder.AddColumn<bool>(
            name: "CanGiveDiscount",
            table: "AspNetUsers",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "CanManageProducts",
            table: "AspNetUsers",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "CanSellOnCredit",
            table: "AspNetUsers",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "CanViewAllInvoices",
            table: "AspNetUsers",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "CanViewCostAndProfit",
            table: "AspNetUsers",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "Expenses",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StoreId = table.Column<int>(type: "int", nullable: false),
                Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Category = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ExpenseDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Expenses", x => x.Id);
                table.ForeignKey(
                    name: "FK_Expenses_Stores_StoreId",
                    column: x => x.StoreId,
                    principalTable: "Stores",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Purchases",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PurchaseNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                StoreId = table.Column<int>(type: "int", nullable: false),
                SupplierName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Purchases", x => x.Id);
                table.ForeignKey(
                    name: "FK_Purchases_Stores_StoreId",
                    column: x => x.StoreId,
                    principalTable: "Stores",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PurchaseItems",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PurchaseId = table.Column<int>(type: "int", nullable: false),
                ProductId = table.Column<int>(type: "int", nullable: true),
                ProductName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Quantity = table.Column<int>(type: "int", nullable: false),
                UnitCost = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                LineTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PurchaseItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_PurchaseItems_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_PurchaseItems_Purchases_PurchaseId",
                    column: x => x.PurchaseId,
                    principalTable: "Purchases",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_StoreId",
            table: "Expenses",
            column: "StoreId");

        migrationBuilder.CreateIndex(
            name: "IX_PurchaseItems_ProductId",
            table: "PurchaseItems",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_PurchaseItems_PurchaseId",
            table: "PurchaseItems",
            column: "PurchaseId");

        migrationBuilder.CreateIndex(
            name: "IX_Purchases_StoreId",
            table: "Purchases",
            column: "StoreId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Expenses");

        migrationBuilder.DropTable(
            name: "PurchaseItems");

        migrationBuilder.DropTable(
            name: "Purchases");

        migrationBuilder.DropColumn(
            name: "IsPaid",
            table: "Invoices");

        migrationBuilder.DropColumn(
            name: "PaidAt",
            table: "Invoices");

        migrationBuilder.DropColumn(
            name: "CanGiveDiscount",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "CanManageProducts",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "CanSellOnCredit",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "CanViewAllInvoices",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "CanViewCostAndProfit",
            table: "AspNetUsers");
    }
}
