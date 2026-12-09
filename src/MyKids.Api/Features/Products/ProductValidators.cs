using FluentValidation;
using MyKids.Api.Common.Pagination;
using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Features.Products;

public sealed class ProductQueryValidator : PaginationQueryValidator<ProductQuery>
{
    public ProductQueryValidator()
    {
        RuleFor(x => x.Search).MaximumLength(100);
        RuleFor(x => x.Category).MaximumLength(100);
        RuleFor(x => x.MinPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxPrice).GreaterThanOrEqualTo(x => x.MinPrice ?? 0)
            .WithMessage("'Max price' must be greater than or equal to 'Min price'.");
        RuleFor(x => x.SortBy).IsInEnum();
    }
}

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Price).GreaterThan(0).PrecisionScale(18, 2, ignoreTrailingZeros: true);
        RuleFor(x => x.InitialStock).InclusiveBetween(0, 1_000_000);
    }
}

public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(x => x)
            .Must(x => x.Name is not null || x.Description is not null || x.Category is not null || x.Price is not null)
            .WithName("request")
            .WithMessage("Send at least one field to update.");

        // Each rule only applies when the field is sent.
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).When(x => x.Name is not null);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100).When(x => x.Category is not null);
        RuleFor(x => x.Price).GreaterThan(0).PrecisionScale(18, 2, ignoreTrailingZeros: true).When(x => x.Price is not null);
    }
}

public sealed class AdjustStockRequestValidator : AbstractValidator<AdjustStockRequest>
{
    public AdjustStockRequestValidator()
    {
        RuleFor(x => x.QuantityChange).NotEqual(0).InclusiveBetween(-1_000_000, 1_000_000);

        // Order-related reasons are written by the order flow, not by hand.
        RuleFor(x => x.Reason)
            .Must(r => r is AdjustmentReason.Restock or AdjustmentReason.Manual)
            .WithMessage("'Reason' must be Restock or Manual.");
    }
}
