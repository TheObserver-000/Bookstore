using Bookstore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bookstore.Infrastructure.Data.Configurations;

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems", table =>
        {
            table.HasCheckConstraint("CK_OrderItems_UnitPrice_NonNegative", "UnitPrice >= 0");
            table.HasCheckConstraint("CK_OrderItems_Quantity_Positive", "Quantity > 0");
            table.HasCheckConstraint("CK_OrderItems_LineTotal_NonNegative", "LineTotal >= 0");
        });

        builder.HasKey(oi => oi.Id);
        builder.Property(oi => oi.OrderId).IsRequired();
        builder.Property(oi => oi.BookId).IsRequired();
        builder.Property(oi => oi.BookTitle).IsRequired().HasMaxLength(200);
        builder.Property(oi => oi.UnitPrice).IsRequired().HasPrecision(18, 2);
        builder.Property(oi => oi.Quantity).IsRequired();
        builder.Property(oi => oi.LineTotal).IsRequired().HasPrecision(18, 2);

        builder.HasIndex(oi => oi.OrderId);
        builder.HasIndex(oi => oi.BookId);

        builder.HasOne(oi => oi.Order)
            .WithMany(o => o.Items)
            .HasForeignKey(oi => oi.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(oi => oi.Book)
            .WithMany(b => b.OrderItems)
            .HasForeignKey(oi => oi.BookId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
