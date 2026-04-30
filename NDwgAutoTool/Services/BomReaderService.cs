using OfficeOpenXml;
using NDwgAutoTool.Models;
using System;
using System.Collections.Generic;
using System.IO;

namespace NDwgAutoTool.Services
{
    public class BomReaderService
    {
        public List<BomRow> ReadBom(string filePath, string drawingPartNo)
        {
            var result = new List<BomRow>();

            ExcelPackage.License.SetNonCommercialPersonal("NDwgAutoTool");

            using var package = new ExcelPackage(new FileInfo(filePath));
            var worksheet = package.Workbook.Worksheets["PARTS_LIST"];

            if (worksheet == null)
                throw new Exception("Sheet PARTS_LIST not found.");

            int row = 2;

            while (true)
            {
                var partNo = worksheet.Cells[row, 2].Text.Trim(); // B

                if (string.IsNullOrWhiteSpace(partNo))
                    break;

                if (partNo.Equals(drawingPartNo, StringComparison.OrdinalIgnoreCase))
                {
                    var subPart = worksheet.Cells[row, 4].Text.Trim();       // D
                    var nomenclature = worksheet.Cells[row, 5].Text.Trim();  // E
                    var qtyText = worksheet.Cells[row, 6].Text.Trim();       // F
                    var flagYesNo = worksheet.Cells[row, 9].Text.Trim();     // I
                    var noteCode = worksheet.Cells[row, 10].Text.Trim();     // J

                    int.TryParse(qtyText, out int qty);

                    result.Add(new BomRow
                    {
                        PartNo = partNo,
                        SubPartNo = subPart,
                        Nomenclature = nomenclature,
                        Quantity = qty,
                        FlagYesNo = flagYesNo,
                        NoteCode = noteCode,

                        // backward compatibility for older logic
                        FlagNote = flagYesNo,
                        Note = noteCode
                    });
                }

                row++;
            }

            return result;
        }
    }
}