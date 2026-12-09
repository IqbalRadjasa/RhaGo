using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RhaGo.Migrations;

/// <inheritdoc />
public partial class _20261209063911_AddDescriptionAndIsActiveToCategories : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Description",
            table: "Categories",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsActive",
            table: "Categories",
            type: "bit",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Description",
            table: "Categories");

        migrationBuilder.DropColumn(
            name: "IsActive",
            table: "Categories");
    }
}
