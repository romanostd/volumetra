using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Volumetra.Models.Migrations;

/// <inheritdoc />
public partial class _20261226231951_DropWithQuantity : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "WithQuantity",
            schema: "models",
            table: "imports");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "WithQuantity",
            schema: "models",
            table: "imports",
            type: "integer",
            nullable: true);
    }
}
