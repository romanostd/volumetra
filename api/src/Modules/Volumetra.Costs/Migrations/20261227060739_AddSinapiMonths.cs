using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Volumetra.Costs.Migrations;

public partial class _20261227060739_AddSinapiMonths : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "sinapi_checks",
            schema: "costs",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_sinapi_checks", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "sinapi_months",
            schema: "costs",
            columns: table => new
            {
                Month = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                Issued = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                Catalogue = table.Column<byte[]>(type: "bytea", nullable: false),
                ImportedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_sinapi_months", x => x.Month);
            });

        migrationBuilder.CreateTable(
            name: "sinapi_prices",
            schema: "costs",
            columns: table => new
            {
                ReferenceId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Month = table.Column<string>(type: "character varying(7)", nullable: false),
                State = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                Basis = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Costs = table.Column<byte[]>(type: "bytea", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_sinapi_prices", x => x.ReferenceId);
                table.ForeignKey(
                    name: "FK_sinapi_prices_sinapi_months_Month",
                    column: x => x.Month,
                    principalSchema: "costs",
                    principalTable: "sinapi_months",
                    principalColumn: "Month",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_sinapi_prices_Month",
            schema: "costs",
            table: "sinapi_prices",
            column: "Month");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "sinapi_checks",
            schema: "costs");

        migrationBuilder.DropTable(
            name: "sinapi_prices",
            schema: "costs");

        migrationBuilder.DropTable(
            name: "sinapi_months",
            schema: "costs");
    }
}
