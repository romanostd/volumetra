using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Volumetra.Costs.Migrations;

/// <inheritdoc />
public partial class _20261227164321_DropSinapiChecks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "sinapi_checks",
            schema: "costs");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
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
    }
}
