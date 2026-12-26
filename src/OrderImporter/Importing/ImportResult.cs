namespace OrderImporter.Importing;

public sealed record ImportError(int LineNumber, string OrderNo, string Field, string Message);

public sealed record ImportResult(int Imported, int Rejected);

public sealed class ImportAbortedException : Exception
{
    public ImportAbortedException(string message) : base(message) { }
}
