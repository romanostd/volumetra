using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Volumetra.Models.Migrations;

/// <inheritdoc />
public partial class _20261227053549_KeepProjects : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "uploads",
            schema: "models",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                VisitorId = table.Column<Guid>(type: "uuid", nullable: false),
                NetworkHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                CountsUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_uploads", x => x.Id);
            });

        migrationBuilder.Sql(
            """
            INSERT INTO models.uploads ("Id", "VisitorId", "NetworkHash", "SizeBytes", "CountsUntil")
            SELECT "Id", "VisitorId", "NetworkHash", "SizeBytes", "CreatedAt" + interval '24 hours' FROM models.imports;
            """);

        migrationBuilder.DropColumn(
            name: "NetworkHash",
            schema: "models",
            table: "imports");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "uploads",
            schema: "models");

        migrationBuilder.AddColumn<string>(
            name: "NetworkHash",
            schema: "models",
            table: "imports",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);
    }
}
