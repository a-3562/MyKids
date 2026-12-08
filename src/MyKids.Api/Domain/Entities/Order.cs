using MyKids.Api.Domain.Enums;
using MyKids.Api.Domain.Exceptions;

namespace MyKids.Api.Domain.Entities;

public class Order : IAuditable
{
    private readonly List<OrderItem> _items = [];

    private Order()
    {
    }

    public Guid Id { get; private set; }

    public Guid CustomerId { get; private set; }

    public User? Customer { get; private set; }

    public OrderStatus Status { get; private set; }

    public decimal TotalAmount { get; private set; }

    /// <summary>
    /// Optimistic concurrency token. Stops two requests (for example pay and cancel)
    /// from both changing the same order.
    /// </summary>
    public Guid Version { get; private set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public static Order Create(Guid customerId)
    {
        return new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            Status = OrderStatus.Pending,
            Version = Guid.NewGuid()
        };
    }

    /// <summary>
    /// Adds a line using the product's current database price; client prices are never used.
    /// </summary>
    public void AddItem(Product product, int quantity)
    {
        EnsurePending("add items to");

        if (!product.IsActive)
        {
            throw new BusinessRuleException($"Product '{product.Name}' is not available.");
        }

        if (quantity <= 0)
        {
            throw new BusinessRuleException("Quantity must be greater than zero.");
        }

        if (_items.Any(i => i.ProductId == product.Id))
        {
            throw new BusinessRuleException($"Product '{product.Name}' is already in the order.");
        }

        _items.Add(OrderItem.Create(Id, product, quantity));
        TotalAmount = _items.Sum(i => i.LineTotal);
    }

    public void MarkPaid() => TransitionTo(OrderStatus.Paid, "pay");

    public void Cancel() => TransitionTo(OrderStatus.Cancelled, "cancel");

    public void MarkFailed() => TransitionTo(OrderStatus.Failed, "fail");

    private void TransitionTo(OrderStatus newStatus, string action)
    {
        EnsurePending(action);

        if (newStatus == OrderStatus.Paid && _items.Count == 0)
        {
            throw new BusinessRuleException("An order without items cannot be paid.");
        }

        Status = newStatus;
        Version = Guid.NewGuid();
    }

    private void EnsurePending(string action)
    {
        if (Status != OrderStatus.Pending)
        {
            throw new BusinessRuleException($"Cannot {action} an order with status '{Status}'.");
        }
    }
}
