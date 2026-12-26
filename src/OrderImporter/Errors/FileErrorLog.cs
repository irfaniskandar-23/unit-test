using OrderImporter.Importing;

namespace OrderImporter.Errors;

public sealed class FileErrorLog : IErrorLog
{
    private readonly string _path;

    public FileErrorLog(string path)
    {
        _path = path;
        if (System.IO.File.Exists(_path))
        {
            System.IO.File.Delete(_path);
        }
    }

    public async Task LogAsync(ImportError error)
    {
        var line = $"Line {error.LineNumber} | {error.OrderNo,-8} | {error.Field,-9} | {error.Message}{Environment.NewLine}";
        await System.IO.File.AppendAllTextAsync(_path, line);
    }
}
