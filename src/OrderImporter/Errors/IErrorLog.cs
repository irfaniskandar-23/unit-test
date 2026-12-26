using OrderImporter.Importing;

namespace OrderImporter.Errors;

public interface IErrorLog
{
    Task LogAsync(ImportError error);
}
