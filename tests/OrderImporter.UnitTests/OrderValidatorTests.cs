using FluentValidation.TestHelper;
using OrderImporter.Orders;
using OrderImporter.Validation;

namespace OrderImporter.UnitTests;

public class OrderValidatorTests
{
    private readonly OrderValidator _validator = new();

    [Fact]
    public void ConsistentRows_NoDuplicateSku_IsValid()
    {
        var group = new OrderGroup("ORD-1001", new[] { Row("KB-0042"), Row("MS-0007") });

        _validator.TestValidate(group).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void DifferentDates_IsInvalid()
    {
        var group = new OrderGroup("ORD-1001", new[]
        {
            Row("KB-0042"),
            Row("MS-0007") with { OrderDate = new DateOnly(2026, 1, 1) }
        });

        _validator.TestValidate(group).ShouldHaveValidationErrorFor(x => x.Rows);
    }

    [Fact]
    public void DifferentEmails_IsInvalid()
    {
        var group = new OrderGroup("ORD-1001", new[]
        {
            Row("KB-0042"),
            Row("MS-0007") with { Email = "other@example.com" }
        });

        _validator.TestValidate(group).ShouldHaveValidationErrorFor(x => x.Rows);
    }

    [Fact]
    public void DifferentCurrencies_IsInvalid()
    {
        var group = new OrderGroup("ORD-1001", new[]
        {
            Row("KB-0042"),
            Row("MS-0007") with { Currency = "USD" }
        });

        _validator.TestValidate(group).ShouldHaveValidationErrorFor(x => x.Rows);
    }

    [Fact]
    public void DuplicateSku_IsInvalid()
    {
        var group = new OrderGroup("ORD-1001", new[] { Row("KB-0042"), Row("KB-0042") });

        _validator.TestValidate(group).ShouldHaveValidationErrorFor(x => x.Rows);
    }

    private static OrderRow Row(string sku) => new(
        LineNumber: 2,
        OrderNo: "ORD-1001",
        OrderDate: new DateOnly(2026, 12, 1),
        Customer: "Alice Tan",
        Email: "alice@example.com",
        Phone: "+60123456789",
        Sku: sku,
        Quantity: 2,
        UnitPrice: 89.90m,
        Currency: "MYR",
        Discount: 10m);
}
