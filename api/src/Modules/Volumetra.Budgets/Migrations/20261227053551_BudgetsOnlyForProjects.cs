using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Volumetra.Budgets.Migrations;

/// <inheritdoc />
public partial class _20261227053551_BudgetsOnlyForProjects : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""DELETE FROM budgets.budgets WHERE "ProjectId" IS NULL""");

        migrationBuilder.DropIndex(
            name: "IX_budgets_ImportId",
            schema: "budgets",
            table: "budgets");

        migrationBuilder.DropCheckConstraint(
            name: "CK_budgets_owner",
            schema: "budgets",
            table: "budgets");

        migrationBuilder.DropColumn(
            name: "ImportId",
            schema: "budgets",
            table: "budgets");

        migrationBuilder.AlterColumn<Guid>(
            name: "ProjectId",
            schema: "budgets",
            table: "budgets",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldNullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Guid>(
            name: "ProjectId",
            schema: "budgets",
            table: "budgets",
            type: "uuid",
            nullable: true,
            oldClrType: typeof(Guid),
            oldType: "uuid");

        migrationBuilder.AddColumn<Guid>(
            name: "ImportId",
            schema: "budgets",
            table: "budgets",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_budgets_ImportId",
            schema: "budgets",
            table: "budgets",
            column: "ImportId",
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "CK_budgets_owner",
            schema: "budgets",
            table: "budgets",
            sql: "num_nonnulls(\"ImportId\", \"ProjectId\") = 1");
    }
}
