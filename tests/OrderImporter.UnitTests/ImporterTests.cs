using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using OrderImporter.Errors;
using OrderImporter.Importing;
using OrderImporter.Orders;
using OrderImporter.Storage;

namespace OrderImporter.UnitTests;

public class ImporterTests
{
    private const string Header =
        "OrderNo,OrderDate,Customer,Email,Phone,Sku,Qty,UnitPrice,Currency,Discount";

    private readonly IOrderRepository _repository = Substitute.For<IOrderRepository>();
    private readonly IErrorLog _errorLog = Substitute.For<IErrorLog>();
    private readonly Importer _importer;

    public ImporterTests()
    {
        _repository.SaveAsync(Arg.Any<Order>()).Returns(true);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 25, 0, 0, 0, TimeSpan.Zero));
        _importer = new Importer(_repository, _errorLog, clock);
    }

    private static TextReader Csv(params string[] rows) =>
        new StringReader(string.Join("\n", new[] { Header }.Concat(rows)));

    private const string GoodRow =
        "ORD-1001,2026-12-01,Alice Tan,alice@example.com,+60123456789,KB-0042,2,89.90,MYR,10%";

    [Fact]
    public async Task ValidOrder_IsSavedOnce_AndNothingLogged()
    {
        var result = await _importer.ImportAsync(Csv(GoodRow));

        Assert.Equal(new ImportResult(1, 0), result);
        await _repository.Received(1).SaveAsync(Arg.Any<Order>());
        await _errorLog.DidNotReceive().LogAsync(Arg.Any<ImportError>());
    }

    [Fact]
    public async Task RejectedOrder_IsLogged_AndNeverSaved()
    {
        var badQty = "ORD-1002,2026-12-01,Bob Lee,bob@example.com,,KB-0042,0,89.90,MYR,";

        var result = await _importer.ImportAsync(Csv(badQty));

        Assert.Equal(new ImportResult(0, 1), result);
        await _repository.DidNotReceive().SaveAsync(Arg.Any<Order>());
        await _errorLog.Received().LogAsync(Arg.Is<ImportError>(e => e.LineNumber == 2 && e.Field == "Quantity"));
    }

    [Fact]
    public async Task OneBadRow_RejectsTheWholeOrder()
    {
        var line1 = "ORD-1001,2026-12-01,Alice Tan,alice@example.com,+60123456789,KB-0042,2,89.90,MYR,10%";
        var line2 = "ORD-1001,2026-12-01,Alice Tan,alice@example.com,+60123456789,MS-0007,0,89.90,MYR,";

        var result = await _importer.ImportAsync(Csv(line1, line2));

        Assert.Equal(new ImportResult(0, 1), result);
        await _repository.DidNotReceive().SaveAsync(Arg.Any<Order>());
    }

    [Fact]
    public async Task BadOrder_DoesNotStopLaterGoodOrders()
    {
        var bad = "ORD-1002,2026-12-01,Bob Lee,bob@example.com,,KB-0042,0,89.90,MYR,";

        var result = await _importer.ImportAsync(Csv(bad, GoodRow));

        Assert.Equal(new ImportResult(1, 1), result);
        await _repository.Received(1).SaveAsync(Arg.Any<Order>());
    }

    [Fact]
    public async Task DuplicateOrder_IsCountedRejected_AndLogged()
    {
        _repository.SaveAsync(Arg.Any<Order>()).Returns(false);

        var result = await _importer.ImportAsync(Csv(GoodRow));

        Assert.Equal(new ImportResult(0, 1), result);
        await _errorLog.Received().LogAsync(Arg.Is<ImportError>(e => e.Field == "OrderNo"));
    }

    [Fact]
    public async Task DatabaseFailure_LogsAndStops()
    {
        _repository.SaveAsync(Arg.Any<Order>()).Returns<bool>(_ => throw new InvalidOperationException("db down"));

        await Assert.ThrowsAsync<ImportAbortedException>(() => _importer.ImportAsync(Csv(GoodRow)));

        await _errorLog.Received().LogAsync(Arg.Is<ImportError>(e => e.Field == "Database"));
    }

    [Fact]
    public async Task WrongHeader_ThrowsAndLogsFileError()
    {
        var reader = new StringReader("not,the,right,header");

        await Assert.ThrowsAsync<ImportAbortedException>(() => _importer.ImportAsync(reader));
        await _errorLog.Received().LogAsync(Arg.Is<ImportError>(e => e.Field == "File"));
    }

    [Fact]
    public async Task HeaderOnly_ImportsNothing()
    {
        var result = await _importer.ImportAsync(Csv());

        Assert.Equal(new ImportResult(0, 0), result);
        await _repository.DidNotReceive().SaveAsync(Arg.Any<Order>());
    }

    [Fact]
    public async Task SampleFile_FrozenClock_ImportsOneRejectsTwo()
    {
        var reader = new StringReader(string.Join("\n",
            Header,
            "ord-1001,2026-12-01,  Alice   Tan ,ALICE@Example.com,012-345 6789,kb-0042,2,\"1,299.90\",RM,10%",
            "ORD-1001,01/12/2026,Alice Tan,alice@example.com,+60123456789,MS-0007,1,89.90,MYR,",
            "ORD-1002,15 Dec 2026,Bob Lee,bob@example.com,,KB-0042,0,1299.90,MYR,",
            "ORD-1003,2099-01-01,Carol Ng,carol@,,XX,1,-5,EUR,80%"));

        var result = await _importer.ImportAsync(reader);

        Assert.Equal(new ImportResult(1, 2), result);
        await _repository.Received(1).SaveAsync(Arg.Is<Order>(o => o.OrderNo == "ORD-1001" && o.Total == 2429.72m));
    }
}
