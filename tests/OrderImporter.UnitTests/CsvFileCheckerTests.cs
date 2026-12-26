using OrderImporter.File;
using OrderImporter.Files;
public class CsvFileCheckerTests
{
    private const string ExpectedHeader =
    "OrderNo,OrderDate,Customer,Email,Phone,Sku,Qty,UnitPrice,Currency,Discount";
    private const string SwappedHeader =
    "OrderNo,OrderDate,Email,Customer,Phone,Sku,Qty,UnitPrice,Currency,Discount";

    private const string MissingDiscount =
    "OrderNo,OrderDate,Customer,Email,Phone,Sku,Qty,UnitPrice,Currency";

    [Theory]
    [InlineData(".csv", FileCheckResultEnum.Valid)]
    [InlineData(".CSV", FileCheckResultEnum.Valid)]
    [InlineData(".xlsx", FileCheckResultEnum.Invalid)]
    public void CheckExtension_ReturnsExepectedResult(string extension, FileCheckResultEnum expected)
    {
        var result = CsvFileChecker.CheckFileExtension(extension);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(ExpectedHeader, FileCheckResultEnum.Valid)]
    [InlineData(ExpectedHeader + ",Notes", FileCheckResultEnum.WrongHeader)]
    [InlineData(SwappedHeader, FileCheckResultEnum.WrongHeader)]
    [InlineData(MissingDiscount, FileCheckResultEnum.WrongHeader)]
    [InlineData("", FileCheckResultEnum.Empty)]
    [InlineData(" ", FileCheckResultEnum.Empty)]

    public void CheckHeader_ReturnsExpectedResult(string header, FileCheckResultEnum expected)
    {
        var result = CsvFileChecker.CheckHeader(header);
        Assert.Equal(expected, result);
    }
}