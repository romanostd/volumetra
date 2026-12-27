using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Volumetra.Models.Migrations;

/// <inheritdoc />
public partial class _20261227045005_LinkImportToRequest : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "TraceParent",
            schema: "models",
            table: "imports",
            type: "character varying(55)",
            maxLength: 55,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "TraceParent",
            schema: "models",
            table: "imports");
    }
}
