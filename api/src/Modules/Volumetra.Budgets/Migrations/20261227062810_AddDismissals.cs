using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Volumetra.Budgets.Migrations;

/// <inheritdoc />
public partial class _20261227062810_AddDismissals : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "dismissals",
            schema: "budgets",
            columns: table => new
            {
                BudgetId = table.Column<Guid>(type: "uuid", nullable: false),
                Model = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Line = table.Column<string>(type: "text", nullable: false),
                Composition = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_dismissals", x => new { x.BudgetId, x.Model, x.Line, x.Composition });
                table.ForeignKey(
                    name: "FK_dismissals_budgets_BudgetId",
                    column: x => x.BudgetId,
                    principalSchema: "budgets",
                    principalTable: "budgets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "dismissals",
            schema: "budgets");
    }
}
