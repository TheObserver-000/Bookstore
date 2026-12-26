using Bookstore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bookstore.Infrastructure.Data.Configurations;

public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.ToTable("CartItems", table =>
        {
            table.HasCheckConstraint("CK_CartItems_Quantity_Positive", "Quantity > 0");
        });

        builder.HasKey(ci => ci.Id);
        builder.Property(ci => ci.CartId).IsRequired();
        builder.Property(ci => ci.BookId).IsRequired();
        builder.Property(ci => ci.Quantity).IsRequired();

        builder.HasIndex(ci => new { ci.CartId, ci.BookId }).IsUnique();
        builder.HasIndex(ci => ci.CartId);
        builder.HasIndex(ci => ci.BookId);

        builder.HasOne(ci => ci.Cart)
            .WithMany(c => c.Items)
            .HasForeignKey(ci => ci.CartId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ci => ci.Book)
            .WithMany(b => b.CartItems)
            .HasForeignKey(ci => ci.BookId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
