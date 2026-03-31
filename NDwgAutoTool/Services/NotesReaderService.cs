using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NDwgAutoTool.Services
{
    public class NotesReaderService
    {
        public List<string> GetRequiredNoteTokens(string filePath, string drawingPartNo)
        {
            ExcelPackage.License.SetNonCommercialPersonal("NDwgAutoTool");

            using var package = new ExcelPackage(new FileInfo(filePath));

            var worksheet = package.Workbook.Worksheets["Note,様式3作業Sheet"];
            if (worksheet == null)
                throw new Exception("Sheet 'Note,様式3作業Sheet' not found in N-DWG Auto Tool file.");

            var result = new List<string>();

            int row = 21;
            bool foundAny = false;

            while (true)
            {
                string colA = worksheet.Cells[row, 1].Text.Trim(); // A
                string colD = worksheet.Cells[row, 4].Text.Trim(); // D

                if (string.IsNullOrWhiteSpace(colA) && string.IsNullOrWhiteSpace(colD))
                    break;

                // A/B pair -> SE03
                if (colA.Equals(drawingPartNo, StringComparison.OrdinalIgnoreCase))
                {
                    string se03 = worksheet.Cells[row, 2].Text.Trim(); // B
                    if (se03.Equals("SE03", StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add("SE03");
                        foundAny = true;
                    }
                }

                // D/F pair -> main note token
                if (colD.Equals(drawingPartNo, StringComparison.OrdinalIgnoreCase))
                {
                    string note787 = worksheet.Cells[row, 6].Text.Trim(); // F
                    if (!string.IsNullOrWhiteSpace(note787))
                    {
                        result.Add(note787);
                        foundAny = true;
                    }
                }

                row++;
            }

            if (!foundAny)
                throw new Exception($"Drawing {drawingPartNo} not found in sheet 'Note,様式3作業Sheet'.");

            return result
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}