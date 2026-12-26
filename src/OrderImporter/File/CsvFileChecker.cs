using System;
using OrderImporter.Files;

namespace OrderImporter.File;

public static class CsvFileChecker
{
    private const string ExpectedHeader =
    "OrderNo,OrderDate,Customer,Email,Phone,Sku,Qty,UnitPrice,Currency,Discount";
    public static FileCheckResultEnum CheckFileExtension(string extension) 
    {
      bool isCsv = string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase);
       return isCsv ? FileCheckResultEnum.Valid : FileCheckResultEnum.Invalid;
    }

    public static FileCheckResultEnum CheckHeader(string header)
    {
        if (string.IsNullOrWhiteSpace(header))
        {
            return FileCheckResultEnum.Empty;
        }

        return header == ExpectedHeader ? FileCheckResultEnum.Valid : FileCheckResultEnum.WrongHeader;
    }
}
