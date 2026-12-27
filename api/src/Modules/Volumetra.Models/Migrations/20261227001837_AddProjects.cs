using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Volumetra.Models.Migrations;

public partial class _20261227001837_AddProjects : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "projects",
            schema: "models",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                VisitorId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                ModelIds = table.Column<List<Guid>>(type: "uuid[]", nullable: false),
                CountRepetitions = table.Column<bool>(type: "boolean", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_projects", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_projects_VisitorId",
            schema: "models",
            table: "projects",
            column: "VisitorId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "projects",
            schema: "models");
    }
}
