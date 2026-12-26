using FluentValidation;
using OrderImporter.Orders;

namespace OrderImporter.Validation;

public sealed class OrderRowValidator : AbstractValidator<OrderRow>
{
    private static readonly string[] AllowedCurrencies = { "MYR", "SGD", "USD" };
    private const int MaxAgeDays = 365;

    private readonly TimeProvider _clock;

    public OrderRowValidator(TimeProvider clock)
    {
        _clock = clock;

        RuleFor(x => x.OrderNo)
            .Matches(@"^ORD-\d{4}$")
            .WithMessage("Must look like ORD-1234");

        RuleFor(x => x.OrderDate)
            .Must(BeWithinWindow)
            .WithMessage("Must be today or within the last 365 days, not in the future");

        RuleFor(x => x.Customer)
            .NotEmpty()
            .Must(NotStartWithFormulaChar).WithMessage("Must not start with = + - or @")
            .Must(v => !v.Contains('<') && !v.Contains('>')).WithMessage("Must not contain < or >");

        RuleFor(x => x.Email)
            .Matches(@"^[^@\s]+@[^@\s]+\.[^@\s]+$").WithMessage("Invalid email")
            .Must(NotStartWithFormulaChar).WithMessage("Must not start with = + - or @");

        RuleFor(x => x.Phone)
            .Matches(@"^\+\d{8,15}$").WithMessage("Must be + followed by 8-15 digits")
            .When(x => !string.IsNullOrEmpty(x.Phone));

        RuleFor(x => x.Sku)
            .Matches(@"^[A-Z]{2}-\d{4}$")
            .WithMessage("Must look like AB-1234");

        RuleFor(x => x.Quantity)
            .InclusiveBetween(1, 1000);

        RuleFor(x => x.Quantity)
            .GreaterThanOrEqualTo(10)
            .When(x => x.Discount > 20)
            .WithMessage("Must be at least 10 when discount is above 20%");

        RuleFor(x => x.UnitPrice)
            .GreaterThan(0);

        RuleFor(x => x.UnitPrice)
            .Must(p => decimal.Round(p, 2) == p)
            .WithMessage("Must have at most 2 decimal places");

        RuleFor(x => x.Currency)
            .Must(c => AllowedCurrencies.Contains(c))
            .WithMessage("Must be MYR, SGD or USD");

        RuleFor(x => x.Discount)
            .InclusiveBetween(0m, 50m);
    }

    private bool BeWithinWindow(DateOnly date)
    {
        var today = DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);
        return date <= today && date >= today.AddDays(-MaxAgeDays);
    }

    private static bool NotStartWithFormulaChar(string value)
    {
        if (string.IsNullOrEmpty(value)) return true;
        return value[0] is not ('=' or '+' or '-' or '@');
    }
}
