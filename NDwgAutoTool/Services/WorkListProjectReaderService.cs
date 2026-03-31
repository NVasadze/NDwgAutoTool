using OfficeOpenXml;
using System;
using System.IO;
using System.Text.RegularExpressions;

namespace NDwgAutoTool.Services
{
    public class WorkListProjectReaderService
    {
        public string GetProjectCode(string filePath)
        {
            ExcelPackage.License.SetNonCommercialPersonal("NDwgAutoTool");

            using var package = new ExcelPackage(new FileInfo(filePath));
            var worksheet = package.Workbook.Worksheets["DATA"];

            if (worksheet == null)
                throw new Exception("Sheet 'DATA' not found in WORK_LIST file.");

            int row = 1;

            while (true)
            {
                string value = worksheet.Cells[row, 1].Text.Trim(); // Column A

                if (string.IsNullOrWhiteSpace(value))
                {
                    row++;
                    if (row > 50)
                        break;

                    continue;
                }

                return NormalizeProjectCode(value);
            }

            throw new Exception("Project code not found in WORK_LIST DATA sheet column A.");
        }

        private string NormalizeProjectCode(string raw)
        {
            string value = raw.Trim().ToUpper();

            // 787GLY -> 787
            var digitsMatch = Regex.Match(value, @"^\d+");
            if (digitsMatch.Success)
                return digitsMatch.Value;

            // ICE... -> ICE
            var lettersMatch = Regex.Match(value, @"^[A-Z]+");
            if (lettersMatch.Success)
                return lettersMatch.Value;

            return value;
        }
    }
}