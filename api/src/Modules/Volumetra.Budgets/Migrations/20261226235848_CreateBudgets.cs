using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Volumetra.Budgets.Migrations;

public partial class _20261226235848_CreateBudgets : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "budgets");

        migrationBuilder.CreateTable(
            name: "budgets",
            schema: "budgets",
            columns: table => new
            {
                ImportId = table.Column<Guid>(type: "uuid", nullable: false),
                Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_budgets", x => x.ImportId);
            });

        migrationBuilder.CreateTable(
            name: "items",
            schema: "budgets",
            columns: table => new
            {
                ImportId = table.Column<Guid>(type: "uuid", nullable: false),
                Line = table.Column<string>(type: "text", nullable: false),
                Composition = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Measure = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Factor = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                Order = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_items", x => new { x.ImportId, x.Line, x.Composition });
                table.ForeignKey(
                    name: "FK_items_budgets_ImportId",
                    column: x => x.ImportId,
                    principalSchema: "budgets",
                    principalTable: "budgets",
                    principalColumn: "ImportId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.Sql(
            """
            ALTER TABLE budgets.budgets ADD CONSTRAINT "FK_budgets_imports_ImportId"
            FOREIGN KEY ("ImportId") REFERENCES models.imports ("Id") ON DELETE CASCADE
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "items",
            schema: "budgets");

        migrationBuilder.DropTable(
            name: "budgets",
            schema: "budgets");
    }
}
