using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Shop.Catalog.Data;

public sealed class Product
{
    public Guid Id { get; set; }
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Brand { get; set; } = "Other";
    public bool IsActive { get; set; } = true;
    public string Description { get; set; } = "";
    public int PriceMinor { get; set; }
    public string Currency { get; set; } = "";
    public int AvailableQuantity { get; set; }
    public string? ImageFileName { get; set; }
    public string? ImageAltText { get; set; }
    public string? ImageSha256 { get; set; }
}

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var product = modelBuilder.Entity<Product>();
        product.ToTable("products", table =>
        {
            table.HasCheckConstraint("ck_products_price", "price_minor >= 0");
            table.HasCheckConstraint("ck_products_quantity", "available_quantity >= 0");
        });
        product.HasKey(item => item.Id);
        product.HasIndex(item => item.Sku).IsUnique().HasDatabaseName("ux_products_sku");
        product.Property(item => item.Id).HasColumnName("id");
        product.Property(item => item.Sku).HasColumnName("sku").HasMaxLength(40);
        product.Property(item => item.Name).HasColumnName("name").HasMaxLength(160);
        product.Property(item => item.Category).HasColumnName("category").HasMaxLength(100);
        product.Property(item => item.Brand).HasColumnName("brand").HasMaxLength(100).HasDefaultValue("Other");
        product.Property(item => item.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        product.Property(item => item.Description).HasColumnName("description").HasMaxLength(1600);
        product.Property(item => item.PriceMinor).HasColumnName("price_minor");
        product.Property(item => item.Currency).HasColumnName("currency").HasMaxLength(3);
        product.Property(item => item.AvailableQuantity).HasColumnName("available_quantity");
        product.Property(item => item.ImageFileName).HasColumnName("image_file_name");
        product.Property(item => item.ImageAltText).HasColumnName("image_alt_text");
        product.Property(item => item.ImageSha256).HasColumnName("image_sha256");
    }
}

public sealed class DesignTimeCatalog : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CatalogDbContext>()
            .UseNpgsql("Host=127.0.0.1;Database=catalogdb;Username=postgres").Options);
}
