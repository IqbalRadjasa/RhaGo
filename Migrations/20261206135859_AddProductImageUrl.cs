using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RhaGo.Migrations;

/// <inheritdoc />
public partial class _20261206135859_AddProductImageUrl : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ImageUrl",
            table: "Products",
            type: "nvarchar(260)",
            maxLength: 260,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ImageUrl",
            table: "Products");
    }
}
