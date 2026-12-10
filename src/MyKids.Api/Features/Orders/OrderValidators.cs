using FluentValidation;
using MyKids.Api.Common.Pagination;

namespace MyKids.Api.Features.Orders;

public sealed class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        RuleFor(x => x.Items)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(items => items.Count <= 50).WithMessage("An order can contain at most 50 products.")
            .Must(items => items.Select(i => i.ProductId).Distinct().Count() == items.Count)
            .WithMessage("Each product can appear only once; increase its quantity instead.");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).NotEmpty();
            item.RuleFor(i => i.Quantity).InclusiveBetween(1, 100);
        });
    }
}

public sealed class OrderQueryValidator : PaginationQueryValidator<OrderQuery>
{
    public OrderQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
    }
}

public sealed class AdminOrderQueryValidator : PaginationQueryValidator<AdminOrderQuery>
{
    public AdminOrderQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.CustomerId).NotEmpty().When(x => x.CustomerId is not null);
    }
}
