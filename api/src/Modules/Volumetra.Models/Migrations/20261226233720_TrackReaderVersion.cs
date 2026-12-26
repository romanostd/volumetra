using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Volumetra.Models.Migrations;

/// <inheritdoc />
public partial class _20261226233720_TrackReaderVersion : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Reader",
            schema: "models",
            table: "imports",
            type: "integer",
            nullable: false,
            defaultValue: 0);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Reader",
            schema: "models",
            table: "imports");
    }
}
