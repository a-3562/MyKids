using FluentValidation;

namespace MyKids.Api.Common.Pagination;

public class PaginationQueryValidator<T> : AbstractValidator<T>
    where T : PaginationQuery
{
    public PaginationQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PaginationQuery.MaxPageSize);
    }
}

public sealed class PaginationQueryValidator : PaginationQueryValidator<PaginationQuery>;
