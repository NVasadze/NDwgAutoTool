using OfficeOpenXml;
using System;
using System.IO;
using NDwgAutoTool.Models;

namespace NDwgAutoTool.Services
{
    public class WorkListReaderService
    {
        public string GetTitleFromWorkList(string filePath, string drawingPartNo)
        {
            ExcelPackage.License.SetNonCommercialPersonal("NDwgAutoTool");

            using var package = new ExcelPackage(new FileInfo(filePath));
            var worksheet = package.Workbook.Worksheets["PARTS_LIST"];

            if (worksheet == null)
                throw new Exception("Sheet PARTS_LIST not found in WORK_LIST file.");

            int row = 2;

            while (true)
            {
                var partNo = worksheet.Cells[row, 3].Text.Trim(); // Column C
                if (string.IsNullOrWhiteSpace(partNo))
                    break;

                if (partNo.Equals(drawingPartNo, StringComparison.OrdinalIgnoreCase))
                {
                    var title = worksheet.Cells[row, 4].Text.Trim(); // Column D

                    if (string.IsNullOrWhiteSpace(title))
                        throw new Exception($"Title is empty for drawing {drawingPartNo} in WORK_LIST.");

                    return title;
                }

                row++;
            }

            throw new Exception($"Drawing {drawingPartNo} not found in WORK_LIST PARTS_LIST sheet.");
        }

        public SignatureInfo GetSignatureFromWorkList(string filePath)
        {
            ExcelPackage.License.SetNonCommercialPersonal("NDwgAutoTool");

            using var package = new ExcelPackage(new FileInfo(filePath));
            var worksheet = package.Workbook.Worksheets["DATA"];

            if (worksheet == null)
                throw new Exception("Sheet DATA not found in WORK_LIST file.");

            var result = new SignatureInfo();

            // Date value is in D1
            var rawDate = worksheet.Cells[1, 4].Text.Trim();

            if (DateTime.TryParse(rawDate, out var parsedDate))
                result.Date = parsedDate.ToString("yyyy/MM/dd");
            else
                result.Date = rawDate;

            int row = 2;

            while (true)
            {
                string role = worksheet.Cells[row, 3].Text.Trim(); // C
                string name = worksheet.Cells[row, 4].Text.Trim(); // D

                if (string.IsNullOrWhiteSpace(role) && string.IsNullOrWhiteSpace(name))
                    break;

                if (role.Equals("Approved", StringComparison.OrdinalIgnoreCase))
                    result.Approver = name;
                else if (role.Equals("Checked", StringComparison.OrdinalIgnoreCase))
                    result.Checker = name;
                else if (role.Equals("Engineered", StringComparison.OrdinalIgnoreCase))
                    result.Engineer = name;

                row++;
            }

            if (string.IsNullOrWhiteSpace(result.Date))
                throw new Exception("Signature date is empty in WORK_LIST DATA sheet.");

            return result;
        }
    }
}