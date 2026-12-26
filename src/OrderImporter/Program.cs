using Npgsql;
using OrderImporter.Errors;
using OrderImporter.File;
using OrderImporter.Files;
using OrderImporter.Importing;
using OrderImporter.Storage;

if (args.Length < 1)
{
    Console.Error.WriteLine("Usage: OrderImporter <path-to-csv>");
    return 1;
}

var path = args[0];

if (CsvFileChecker.CheckFileExtension(Path.GetExtension(path)) != FileCheckResultEnum.Valid)
{
    Console.Error.WriteLine($"Not a .csv file: {path}");
    return 1;
}

var connectionString = Environment.GetEnvironmentVariable("ORDERS_DB")
    ?? "Host=localhost;Port=5432;Database=orders;Username=postgres;Password=postgres";

var errorLog = new FileErrorLog(Path.ChangeExtension(path, ".error"));

try
{
    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();
    await DatabaseSchema.EnsureCreatedAsync(connection);
}
catch (Exception ex)
{
    await errorLog.LogAsync(new ImportError(0, "", "Database", ex.Message));
    Console.Error.WriteLine($"Database unavailable: {ex.Message}");
    return 1;
}

var repository = new PostgresOrderRepository(connectionString);
var importer = new Importer(repository, errorLog, TimeProvider.System);

try
{
    using var reader = new StreamReader(path);
    var result = await importer.ImportAsync(reader);
    Console.WriteLine($"Imported {result.Imported}, rejected {result.Rejected}");
    return 0;
}
catch (ImportAbortedException ex)
{
    Console.Error.WriteLine($"Import aborted: {ex.Message}");
    return 1;
}
