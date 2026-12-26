using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Volumetra.Models.Migrations;

/// <inheritdoc />
public partial class _20261226222145_CreateImports : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "models");

        migrationBuilder.CreateTable(
            name: "imports",
            schema: "models",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                VisitorId = table.Column<Guid>(type: "uuid", nullable: false),
                FileName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                ContentHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Schema = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Failure = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                Attempt = table.Column<int>(type: "integer", nullable: false),
                LeaseUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Elements = table.Column<int>(type: "integer", nullable: true),
                WithQuantity = table.Column<int>(type: "integer", nullable: true),
                Problems = table.Column<int>(type: "integer", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_imports", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "import_files",
            schema: "models",
            columns: table => new
            {
                ImportId = table.Column<Guid>(type: "uuid", nullable: false),
                Gzip = table.Column<byte[]>(type: "bytea", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_import_files", x => x.ImportId);
                table.ForeignKey(
                    name: "FK_import_files_imports_ImportId",
                    column: x => x.ImportId,
                    principalSchema: "models",
                    principalTable: "imports",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "import_results",
            schema: "models",
            columns: table => new
            {
                ImportId = table.Column<Guid>(type: "uuid", nullable: false),
                ElementsJson = table.Column<string>(type: "json", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_import_results", x => x.ImportId);
                table.ForeignKey(
                    name: "FK_import_results_imports_ImportId",
                    column: x => x.ImportId,
                    principalSchema: "models",
                    principalTable: "imports",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_imports_Status",
            schema: "models",
            table: "imports",
            column: "Status",
            unique: true,
            filter: "\"Status\" = 'Processing'");

        migrationBuilder.CreateIndex(
            name: "IX_imports_VisitorId_ContentHash",
            schema: "models",
            table: "imports",
            columns: new[] { "VisitorId", "ContentHash" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "import_files",
            schema: "models");

        migrationBuilder.DropTable(
            name: "import_results",
            schema: "models");

        migrationBuilder.DropTable(
            name: "imports",
            schema: "models");
    }
}
