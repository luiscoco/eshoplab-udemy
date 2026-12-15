using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop.Catalog.Migrations;

/// <inheritdoc />
public partial class _20261215143618_CatalogFacets : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "brand",
            table: "products",
            type: "character varying(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "Other");

        migrationBuilder.AddColumn<bool>(
            name: "is_active",
            table: "products",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.Sql("""
            UPDATE products SET brand = CASE sku
                WHEN 'CL-MUG-300' THEN 'Canyon'
                WHEN 'TR-FLASK-750' THEN 'Trail'
                WHEN 'CV-PACK-18' THEN 'Trail'
                WHEN 'PD-KIT-A5' THEN 'Canyon'
            END
            WHERE sku IN ('CL-MUG-300', 'TR-FLASK-750', 'CV-PACK-18', 'PD-KIT-A5');
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "brand",
            table: "products");

        migrationBuilder.DropColumn(
            name: "is_active",
            table: "products");
    }
}
