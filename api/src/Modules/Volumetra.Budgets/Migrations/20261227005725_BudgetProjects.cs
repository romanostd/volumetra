using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Volumetra.Budgets.Migrations;

public partial class _20261227005725_BudgetProjects : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_items_budgets_ImportId",
            schema: "budgets",
            table: "items");

        migrationBuilder.DropPrimaryKey(
            name: "PK_items",
            schema: "budgets",
            table: "items");

        migrationBuilder.DropPrimaryKey(
            name: "PK_budgets",
            schema: "budgets",
            table: "budgets");

        migrationBuilder.RenameColumn(
            name: "ImportId",
            schema: "budgets",
            table: "items",
            newName: "BudgetId");

        migrationBuilder.AddColumn<string>(
            name: "Model",
            schema: "budgets",
            table: "items",
            type: "character varying(50)",
            maxLength: 50,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AlterColumn<Guid>(
            name: "ImportId",
            schema: "budgets",
            table: "budgets",
            type: "uuid",
            nullable: true,
            oldClrType: typeof(Guid),
            oldType: "uuid");

        migrationBuilder.AddColumn<Guid>(
            name: "Id",
            schema: "budgets",
            table: "budgets",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.AddColumn<Guid>(
            name: "ProjectId",
            schema: "budgets",
            table: "budgets",
            type: "uuid",
            nullable: true);

        migrationBuilder.Sql(
            """
            UPDATE budgets.budgets SET "Id" = "ImportId";
            UPDATE budgets.items SET "Model" = "BudgetId"::text;
            ALTER TABLE budgets.budgets ADD CONSTRAINT "FK_budgets_projects_ProjectId"
            FOREIGN KEY ("ProjectId") REFERENCES models.projects ("Id") ON DELETE CASCADE;
            """);

        migrationBuilder.AddPrimaryKey(
            name: "PK_items",
            schema: "budgets",
            table: "items",
            columns: new[] { "BudgetId", "Model", "Line", "Composition" });

        migrationBuilder.AddPrimaryKey(
            name: "PK_budgets",
            schema: "budgets",
            table: "budgets",
            column: "Id");

        migrationBuilder.CreateIndex(
            name: "IX_budgets_ImportId",
            schema: "budgets",
            table: "budgets",
            column: "ImportId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_budgets_ProjectId",
            schema: "budgets",
            table: "budgets",
            column: "ProjectId",
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "CK_budgets_owner",
            schema: "budgets",
            table: "budgets",
            sql: "num_nonnulls(\"ImportId\", \"ProjectId\") = 1");

        migrationBuilder.AddForeignKey(
            name: "FK_items_budgets_BudgetId",
            schema: "budgets",
            table: "items",
            column: "BudgetId",
            principalSchema: "budgets",
            principalTable: "budgets",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""DELETE FROM budgets.budgets WHERE "ImportId" IS NULL""");

        migrationBuilder.DropForeignKey(
            name: "FK_items_budgets_BudgetId",
            schema: "budgets",
            table: "items");

        migrationBuilder.DropPrimaryKey(
            name: "PK_items",
            schema: "budgets",
            table: "items");

        migrationBuilder.DropPrimaryKey(
            name: "PK_budgets",
            schema: "budgets",
            table: "budgets");

        migrationBuilder.DropIndex(
            name: "IX_budgets_ImportId",
            schema: "budgets",
            table: "budgets");

        migrationBuilder.DropIndex(
            name: "IX_budgets_ProjectId",
            schema: "budgets",
            table: "budgets");

        migrationBuilder.DropCheckConstraint(
            name: "CK_budgets_owner",
            schema: "budgets",
            table: "budgets");

        migrationBuilder.Sql("""UPDATE budgets.items SET "BudgetId" = "Model"::uuid""");

        migrationBuilder.DropColumn(
            name: "Model",
            schema: "budgets",
            table: "items");

        migrationBuilder.DropColumn(
            name: "Id",
            schema: "budgets",
            table: "budgets");

        migrationBuilder.DropColumn(
            name: "ProjectId",
            schema: "budgets",
            table: "budgets");

        migrationBuilder.RenameColumn(
            name: "BudgetId",
            schema: "budgets",
            table: "items",
            newName: "ImportId");

        migrationBuilder.AlterColumn<Guid>(
            name: "ImportId",
            schema: "budgets",
            table: "budgets",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldNullable: true);

        migrationBuilder.AddPrimaryKey(
            name: "PK_items",
            schema: "budgets",
            table: "items",
            columns: new[] { "ImportId", "Line", "Composition" });

        migrationBuilder.AddPrimaryKey(
            name: "PK_budgets",
            schema: "budgets",
            table: "budgets",
            column: "ImportId");

        migrationBuilder.AddForeignKey(
            name: "FK_items_budgets_ImportId",
            schema: "budgets",
            table: "items",
            column: "ImportId",
            principalSchema: "budgets",
            principalTable: "budgets",
            principalColumn: "ImportId",
            onDelete: ReferentialAction.Cascade);
    }
}
