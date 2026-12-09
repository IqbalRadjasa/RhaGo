using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RhaGo.Migrations;

/// <inheritdoc />
public partial class _20261207131046_AddIsFeaturedToProducts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsFeatured",
            table: "Products",
            type: "bit",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "IsFeatured",
            table: "Products");
    }
}
