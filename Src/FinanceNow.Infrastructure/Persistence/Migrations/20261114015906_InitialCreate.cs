using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FinanceNow.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261114015906_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Categories",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Type = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Categories", x => x.Id);
                table.CheckConstraint("CK_Categories_Type", "[Type] IN (N'Receita', N'Despesa')");
            });

        migrationBuilder.CreateTable(
            name: "FinancialTransactions",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                Type = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                CategoryId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FinancialTransactions", x => x.Id);
                table.CheckConstraint("CK_FinancialTransactions_Amount", "[Amount] > 0");
                table.CheckConstraint("CK_FinancialTransactions_Type", "[Type] IN (N'Receita', N'Despesa')");
                table.ForeignKey(
                    name: "FK_FinancialTransactions_Categories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "Categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            table: "Categories",
            columns: new[] { "Id", "Description", "Type" },
            values: new object[,]
            {
                { 1, "Investimentos", "Receita" },
                { 2, "Aluguel", "Receita" },
                { 3, "Salário", "Receita" },
                { 4, "Extras", "Receita" },
                { 5, "Saúde", "Despesa" },
                { 6, "Transporte", "Despesa" },
                { 7, "Educação", "Despesa" },
                { 8, "Alimentação", "Despesa" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_Categories_Type_Description",
            table: "Categories",
            columns: new[] { "Type", "Description" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FinancialTransactions_CategoryId",
            table: "FinancialTransactions",
            column: "CategoryId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "FinancialTransactions");

        migrationBuilder.DropTable(
            name: "Categories");
    }
}
