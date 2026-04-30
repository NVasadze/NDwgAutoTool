using ClosedXML.Excel;

var path = @"C:\Users\vasadze\Desktop\TEST\Vasadze A350 ICE_XL_GDD_NEW_08.01.2025.xlsx";
using var wb = new XLWorkbook(path);
var ws = wb.Worksheet("OP G4CL");
var usedRange = ws.RangeUsed();
if (usedRange is null)
{
    Console.WriteLine("No used range");
    return;
}

var rows = usedRange.RowsUsed().ToList();
Console.WriteLine($"RowsUsed count: {rows.Count}");
foreach (var row in rows.Take(8))
{
    Console.WriteLine($"Row={row.RowNumber()} A=[{row.Cell(1).GetString()}] S=[{row.Cell(19).GetString()}]");
}

Console.WriteLine("After Skip(2):");
var values = rows
    .Skip(2)
    .Select(r => new { Row = r.RowNumber(), Value = r.Cell(19).GetString().Trim() })
    .Where(x => !string.IsNullOrWhiteSpace(x.Value))
    .Where(x => x.Value != "-")
    .ToList();

foreach (var item in values.Take(10))
{
    Console.WriteLine($"Row={item.Row} Value=[{item.Value}]");
}

Console.WriteLine("Distinct sorted:");
foreach (var value in values.Select(x => x.Value).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
{
    Console.WriteLine(value);
}
