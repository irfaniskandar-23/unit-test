using OrderImporter.Errors;
using OrderImporter.File;
using OrderImporter.Files;
using OrderImporter.Normalization;
using OrderImporter.Orders;
using OrderImporter.Parsing;
using OrderImporter.Storage;
using OrderImporter.Validation;

namespace OrderImporter.Importing;

public sealed class Importer
{
    private const int ExpectedColumns = 10;

    private readonly IOrderRepository _repository;
    private readonly IErrorLog _errorLog;
    private readonly OrderRowValidator _rowValidator;
    private readonly OrderValidator _orderValidator;

    public Importer(IOrderRepository repository, IErrorLog errorLog, TimeProvider clock)
    {
        _repository = repository;
        _errorLog = errorLog;
        _rowValidator = new OrderRowValidator(clock);
        _orderValidator = new OrderValidator();
    }

    public async Task<ImportResult> ImportAsync(TextReader reader)
    {
        var header = await reader.ReadLineAsync();
        var headerCheck = CsvFileChecker.CheckHeader(header ?? "");
        if (headerCheck != FileCheckResultEnum.Valid)
        {
            await _errorLog.LogAsync(new ImportError(1, "", "File", $"Header rejected: {headerCheck}"));
            throw new ImportAbortedException($"Header rejected: {headerCheck}");
        }

        var rawRows = new List<RawOrderRow>();
        var rejected = 0;
        var lineNumber = 1;

        string? line;
        while ((line = await reader.ReadLineAsync()) is not null)
        {
            lineNumber++;

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var fields = CsvLine.Split(line);

            if (fields.Length != ExpectedColumns)
            {
                await _errorLog.LogAsync(new ImportError(lineNumber, "", "Columns",
                    $"Expected {ExpectedColumns} columns, got {fields.Length}"));
                rejected++;
                continue;
            }

            rawRows.Add(Normalize(fields, lineNumber));
        }

        var imported = 0;
        foreach (var group in rawRows.GroupBy(r => r.OrderNo))
        {
            if (await TryImportGroupAsync(group.Key, group.ToList()))
            {
                imported++;
            }
            else
            {
                rejected++;
            }
        }

        return new ImportResult(imported, rejected);
    }

    private async Task<bool> TryImportGroupAsync(string orderNo, List<RawOrderRow> rawRows)
    {
        var parsedRows = new List<OrderRow>();
        var hadError = false;

        foreach (var raw in rawRows)
        {
            if (!OrderRowParser.TryParse(raw, out var row, out var parseErrors))
            {
                foreach (var error in parseErrors)
                {
                    await _errorLog.LogAsync(new ImportError(raw.LineNumber, orderNo, error.Field, error.Message));
                }
                hadError = true;
                continue;
            }

            parsedRows.Add(row!);
        }

        foreach (var row in parsedRows)
        {
            var result = _rowValidator.Validate(row);
            foreach (var failure in result.Errors)
            {
                await _errorLog.LogAsync(new ImportError(row.LineNumber, orderNo, failure.PropertyName, failure.ErrorMessage));
                hadError = true;
            }
        }

        if (hadError)
        {
            return false;
        }

        var groupModel = new OrderGroup(orderNo, parsedRows);
        var orderResult = _orderValidator.Validate(groupModel);
        if (!orderResult.IsValid)
        {
            foreach (var failure in orderResult.Errors)
            {
                await _errorLog.LogAsync(new ImportError(parsedRows[0].LineNumber, orderNo, "Order", failure.ErrorMessage));
            }
            return false;
        }

        var order = BuildOrder(orderNo, parsedRows);

        bool saved;
        try
        {
            saved = await _repository.SaveAsync(order);
        }
        catch (Exception ex)
        {
            await _errorLog.LogAsync(new ImportError(parsedRows[0].LineNumber, orderNo, "Database", ex.Message));
            throw new ImportAbortedException($"Database error on {orderNo}");
        }

        if (!saved)
        {
            await _errorLog.LogAsync(new ImportError(parsedRows[0].LineNumber, orderNo, "OrderNo", "Order already exists"));
            return false;
        }

        return true;
    }

    private static Order BuildOrder(string orderNo, List<OrderRow> rows)
    {
        var first = rows[0];
        var lines = rows
            .Select(r => new OrderLine(r.Sku, r.Quantity, r.UnitPrice, r.Discount))
            .ToList();

        return new Order(orderNo, first.OrderDate, first.Customer, first.Email, first.Phone, first.Currency, lines);
    }

    private static RawOrderRow Normalize(string[] fields, int lineNumber) => new(
        lineNumber,
        OrderNormalizer.NormalizeOrderNo(fields[0]),
        fields[1].Trim(),
        OrderNormalizer.NormalizeCustomer(fields[2]),
        OrderNormalizer.NormalizeEmail(fields[3]),
        OrderNormalizer.NormalizePhone(fields[4]),
        OrderNormalizer.NormalizeSku(fields[5]),
        fields[6].Trim(),
        fields[7].Trim(),
        OrderNormalizer.NormalizeCurrency(fields[8]),
        fields[9].Trim());
}
