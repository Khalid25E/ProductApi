using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProductsApi.Migrations;

/// <inheritdoc />
public partial class _20261220190142_AddCustomersLedgerAndSalesReturns : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "CustomerId",
            table: "Invoices",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "PaidAmount",
            table: "Invoices",
            type: "decimal(18,2)",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "ReturnedAmount",
            table: "Invoices",
            type: "decimal(18,2)",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "ReturnedQuantity",
            table: "InvoiceItems",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.Sql("EXEC(N'UPDATE Invoices SET PaidAmount = Total WHERE IsPaid = 1 AND PaidAmount = 0;');");

        migrationBuilder.CreateTable(
            name: "Customers",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StoreId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Customers", x => x.Id);
                table.ForeignKey(
                    name: "FK_Customers_Stores_StoreId",
                    column: x => x.StoreId,
                    principalTable: "Stores",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "SalesReturns",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StoreId = table.Column<int>(type: "int", nullable: false),
                InvoiceId = table.Column<int>(type: "int", nullable: false),
                ProcessedByUserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                TotalRefundAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                TotalProfitImpact = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SalesReturns", x => x.Id);
                table.ForeignKey(
                    name: "FK_SalesReturns_Invoices_InvoiceId",
                    column: x => x.InvoiceId,
                    principalTable: "Invoices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_SalesReturns_Stores_StoreId",
                    column: x => x.StoreId,
                    principalTable: "Stores",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "CustomerPayments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StoreId = table.Column<int>(type: "int", nullable: false),
                CustomerId = table.Column<int>(type: "int", nullable: false),
                InvoiceId = table.Column<int>(type: "int", nullable: true),
                Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ReceivedByUserId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PaidAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CustomerPayments", x => x.Id);
                table.ForeignKey(
                    name: "FK_CustomerPayments_Customers_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Customers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CustomerPayments_Invoices_InvoiceId",
                    column: x => x.InvoiceId,
                    principalTable: "Invoices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_CustomerPayments_Stores_StoreId",
                    column: x => x.StoreId,
                    principalTable: "Stores",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "SalesReturnItems",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                SalesReturnId = table.Column<int>(type: "int", nullable: false),
                InvoiceItemId = table.Column<int>(type: "int", nullable: false),
                ProductId = table.Column<int>(type: "int", nullable: true),
                ProductName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Quantity = table.Column<int>(type: "int", nullable: false),
                UnitPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                UnitCostPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                LineRefundTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SalesReturnItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_SalesReturnItems_InvoiceItems_InvoiceItemId",
                    column: x => x.InvoiceItemId,
                    principalTable: "InvoiceItems",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_SalesReturnItems_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_SalesReturnItems_SalesReturns_SalesReturnId",
                    column: x => x.SalesReturnId,
                    principalTable: "SalesReturns",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_CustomerId",
            table: "Invoices",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_CustomerPayments_CustomerId",
            table: "CustomerPayments",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_CustomerPayments_InvoiceId",
            table: "CustomerPayments",
            column: "InvoiceId");

        migrationBuilder.CreateIndex(
            name: "IX_CustomerPayments_StoreId",
            table: "CustomerPayments",
            column: "StoreId");

        migrationBuilder.CreateIndex(
            name: "IX_Customers_StoreId_Name",
            table: "Customers",
            columns: new[] { "StoreId", "Name" });

        migrationBuilder.CreateIndex(
            name: "IX_SalesReturnItems_InvoiceItemId",
            table: "SalesReturnItems",
            column: "InvoiceItemId");

        migrationBuilder.CreateIndex(
            name: "IX_SalesReturnItems_ProductId",
            table: "SalesReturnItems",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_SalesReturnItems_SalesReturnId",
            table: "SalesReturnItems",
            column: "SalesReturnId");

        migrationBuilder.CreateIndex(
            name: "IX_SalesReturns_InvoiceId",
            table: "SalesReturns",
            column: "InvoiceId");

        migrationBuilder.CreateIndex(
            name: "IX_SalesReturns_StoreId",
            table: "SalesReturns",
            column: "StoreId");

        migrationBuilder.AddForeignKey(
            name: "FK_Invoices_Customers_CustomerId",
            table: "Invoices",
            column: "CustomerId",
            principalTable: "Customers",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Invoices_Customers_CustomerId",
            table: "Invoices");

        migrationBuilder.DropTable(
            name: "CustomerPayments");

        migrationBuilder.DropTable(
            name: "SalesReturnItems");

        migrationBuilder.DropTable(
            name: "Customers");

        migrationBuilder.DropTable(
            name: "SalesReturns");

        migrationBuilder.DropIndex(
            name: "IX_Invoices_CustomerId",
            table: "Invoices");

        migrationBuilder.DropColumn(
            name: "CustomerId",
            table: "Invoices");

        migrationBuilder.DropColumn(
            name: "PaidAmount",
            table: "Invoices");

        migrationBuilder.DropColumn(
            name: "ReturnedAmount",
            table: "Invoices");

        migrationBuilder.DropColumn(
            name: "ReturnedQuantity",
            table: "InvoiceItems");
    }
}
