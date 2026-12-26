using FluentValidation;
using OrderImporter.Orders;

namespace OrderImporter.Validation;

public sealed class OrderValidator : AbstractValidator<OrderGroup>
{
    public OrderValidator()
    {
        RuleFor(x => x.Rows)
            .Must(AllSame(r => r.OrderDate)).WithMessage("All rows must share the same order date")
            .Must(AllSame(r => r.Email)).WithMessage("All rows must share the same email")
            .Must(AllSame(r => r.Currency)).WithMessage("All rows must share the same currency")
            .Must(NoDuplicateSku).WithMessage("A SKU appears more than once");
    }

    private static Func<IReadOnlyList<OrderRow>, bool> AllSame<T>(Func<OrderRow, T> field) =>
        rows => rows.Select(field).Distinct().Count() <= 1;

    private static bool NoDuplicateSku(IReadOnlyList<OrderRow> rows) =>
        rows.Select(r => r.Sku).Distinct().Count() == rows.Count;
}
