using Bookstore.Domain.Enums;

namespace Bookstore.Domain.Rules;

public static class OrderStatusRules
{
    public static bool CanTransition(OrderStatus from, OrderStatus to)
    {
        return (from, to) switch
        {
            (OrderStatus.Pending, OrderStatus.Confirmed) => true,
            (OrderStatus.Pending, OrderStatus.Cancelled) => true,
            (OrderStatus.Confirmed, OrderStatus.Shipped) => true,
            (OrderStatus.Confirmed, OrderStatus.Cancelled) => true,
            (OrderStatus.Shipped, OrderStatus.Delivered) => true,
            _ => false
        };
    }

    public static bool CanCustomerCancel(OrderStatus status) => status == OrderStatus.Pending;

    public static bool CanAdminCancel(OrderStatus status)
        => status is OrderStatus.Pending or OrderStatus.Confirmed;
}
