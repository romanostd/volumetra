using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Volumetra.Costs.Migrations;

public partial class _20261227001301_CreateReferences : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "costs");

        migrationBuilder.CreateTable(
            name: "references",
            schema: "costs",
            columns: table => new
            {
                VisitorId = table.Column<Guid>(type: "uuid", nullable: false),
                ReferenceId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Content = table.Column<byte[]>(type: "bytea", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_references", x => new { x.VisitorId, x.ReferenceId });
            });

        migrationBuilder.CreateIndex(
            name: "IX_references_ExpiresAt",
            schema: "costs",
            table: "references",
            column: "ExpiresAt");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "references",
            schema: "costs");
    }
}
