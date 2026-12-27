using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Volumetra.Models.Migrations;

/// <inheritdoc />
public partial class _20261227044739_LimitByNetwork : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "NetworkHash",
            schema: "models",
            table: "imports",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "NetworkHash",
            schema: "models",
            table: "imports");
    }
}
