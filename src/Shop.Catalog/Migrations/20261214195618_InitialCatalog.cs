using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop.Catalog.Migrations;

/// <inheritdoc />
public partial class _20261214195618_InitialCatalog : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "products",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                sku = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                description = table.Column<string>(type: "character varying(1600)", maxLength: 1600, nullable: false),
                price_minor = table.Column<int>(type: "integer", nullable: false),
                currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                available_quantity = table.Column<int>(type: "integer", nullable: false),
                image_file_name = table.Column<string>(type: "text", nullable: true),
                image_alt_text = table.Column<string>(type: "text", nullable: true),
                image_sha256 = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_products", x => x.id);
                table.CheckConstraint("ck_products_price", "price_minor >= 0");
                table.CheckConstraint("ck_products_quantity", "available_quantity >= 0");
            });

        migrationBuilder.CreateIndex(
            name: "ux_products_sku",
            table: "products",
            column: "sku",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "products");
    }
}
