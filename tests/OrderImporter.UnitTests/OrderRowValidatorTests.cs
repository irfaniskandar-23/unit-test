using FluentValidation.TestHelper;
using Microsoft.Extensions.Time.Testing;
using OrderImporter.Orders;
using OrderImporter.Validation;

namespace OrderImporter.UnitTests;

public class OrderRowValidatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 25);
    private readonly OrderRowValidator _validator;

    public OrderRowValidatorTests()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 25, 0, 0, 0, TimeSpan.Zero));
        _validator = new OrderRowValidator(clock);
    }

    [Fact]
    public void FullyValidRow_HasNoErrors()
    {
        _validator.TestValidate(ValidRow()).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("ORD-1001", true)]
    [InlineData("ord-1001", false)]
    [InlineData("ORD-101", false)]
    [InlineData("XYZ-1001", false)]
    public void OrderNo_Format(string orderNo, bool valid)
    {
        Check(ValidRow() with { OrderNo = orderNo }, x => x.OrderNo, valid);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(1000, true)]
    [InlineData(1001, false)]
    public void Quantity_Limits(int quantity, bool valid)
    {
        Check(ValidRow() with { Quantity = quantity }, x => x.Quantity, valid);
    }

    [Theory]
    [InlineData(20, 1, true)]
    [InlineData(21, 9, false)]
    [InlineData(21, 10, true)]
    public void Quantity_HighDiscountNeedsBulk(decimal discount, int quantity, bool valid)
    {
        Check(ValidRow() with { Discount = discount, Quantity = quantity }, x => x.Quantity, valid);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void Discount_Limits(decimal discount, bool valid)
    {
        Check(ValidRow() with { Discount = discount }, x => x.Discount, valid);
    }

    public static IEnumerable<object[]> DateCases() => new[]
    {
        new object[] { Today, true },
        new object[] { Today.AddDays(1), false },
        new object[] { Today.AddDays(-365), true },
        new object[] { Today.AddDays(-366), false }
    };

    [Theory]
    [MemberData(nameof(DateCases))]
    public void OrderDate_Window(DateOnly date, bool valid)
    {
        Check(ValidRow() with { OrderDate = date }, x => x.OrderDate, valid);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(0.01, true)]
    [InlineData(1.999, false)]
    public void UnitPrice_PositiveWithTwoDecimals(decimal price, bool valid)
    {
        Check(ValidRow() with { UnitPrice = price }, x => x.UnitPrice, valid);
    }

    [Theory]
    [InlineData("Alice Tan", true)]
    [InlineData("O'Brien", true)]
    [InlineData("Drop Shipping Sdn Bhd", true)]
    [InlineData("", false)]
    [InlineData("=HYPERLINK(1)", false)]
    [InlineData("<script>", false)]
    public void Customer_Rules(string customer, bool valid)
    {
        Check(ValidRow() with { Customer = customer }, x => x.Customer, valid);
    }

    [Theory]
    [InlineData("alice@example.com", true)]
    [InlineData("carol@", false)]
    [InlineData("a@b", false)]
    [InlineData("=a@example.com", false)]
    public void Email_Rules(string email, bool valid)
    {
        Check(ValidRow() with { Email = email }, x => x.Email, valid);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("+60123456789", true)]
    [InlineData("123", false)]
    [InlineData("+60abc", false)]
    public void Phone_OptionalButFormatted(string phone, bool valid)
    {
        Check(ValidRow() with { Phone = phone }, x => x.Phone, valid);
    }

    [Theory]
    [InlineData("KB-0042", true)]
    [InlineData("XX", false)]
    [InlineData("kb-0042", false)]
    public void Sku_Format(string sku, bool valid)
    {
        Check(ValidRow() with { Sku = sku }, x => x.Sku, valid);
    }

    [Theory]
    [InlineData("MYR", true)]
    [InlineData("SGD", true)]
    [InlineData("USD", true)]
    [InlineData("EUR", false)]
    public void Currency_AllowedSet(string currency, bool valid)
    {
        Check(ValidRow() with { Currency = currency }, x => x.Currency, valid);
    }

    private void Check<T>(OrderRow row, System.Linq.Expressions.Expression<Func<OrderRow, T>> field, bool valid)
    {
        var result = _validator.TestValidate(row);
        if (valid)
            result.ShouldNotHaveValidationErrorFor(field);
        else
            result.ShouldHaveValidationErrorFor(field);
    }

    private static OrderRow ValidRow() => new(
        LineNumber: 2,
        OrderNo: "ORD-1001",
        OrderDate: Today,
        Customer: "Alice Tan",
        Email: "alice@example.com",
        Phone: "+60123456789",
        Sku: "KB-0042",
        Quantity: 2,
        UnitPrice: 89.90m,
        Currency: "MYR",
        Discount: 10m);
}
