using Bookstore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bookstore.Infrastructure.Data.Configurations;

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable("Books", table =>
        {
            table.HasCheckConstraint("CK_Books_Price_Positive", "Price > 0");
            table.HasCheckConstraint("CK_Books_StockQuantity_NonNegative", "StockQuantity >= 0");
        });

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Title).IsRequired().HasMaxLength(200);
        builder.Property(b => b.Author).IsRequired().HasMaxLength(150);
        builder.Property(b => b.Description).IsRequired().HasMaxLength(4000);
        builder.Property(b => b.Price).IsRequired().HasPrecision(18, 2);
        builder.Property(b => b.CategoryId).IsRequired();
        builder.Property(b => b.StockQuantity).IsRequired();
        builder.Property(b => b.CoverImagePath).HasMaxLength(255);
        builder.Property(b => b.IsActive).IsRequired().HasDefaultValue(true).HasSentinel(true);
        builder.Property(b => b.CreatedAtUtc).IsRequired();
        builder.Property(b => b.UpdatedAtUtc).IsRequired();

        builder.HasIndex(b => b.Title);
        builder.HasIndex(b => b.CategoryId);
        builder.HasIndex(b => b.IsActive);

        builder.HasOne(b => b.Category)
            .WithMany(c => c.Books)
            .HasForeignKey(b => b.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
