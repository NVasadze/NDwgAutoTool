using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NDwgAutoTool.Services
{
    public class FileFinderService
    {
        private readonly string _rootFolder;

        public FileFinderService()
        {
            _rootFolder = AppDomain.CurrentDomain.BaseDirectory;
        }

        public string? FindBomFile()
        {
            return FindFile(fileName =>
                fileName.Contains("部品表", StringComparison.OrdinalIgnoreCase) ||
                fileName.Contains("PARTS LIST", StringComparison.OrdinalIgnoreCase));
        }

        public string? FindWorkListFile()
        {
            return FindFile(fileName =>
                fileName.EndsWith("WORK_LIST.xlsx", StringComparison.OrdinalIgnoreCase) ||
                fileName.EndsWith("WORK_LIST.xlsm", StringComparison.OrdinalIgnoreCase) ||
                fileName.Contains("WORK_LIST", StringComparison.OrdinalIgnoreCase));
        }

        public string? FindNotesFile()
        {
            return FindFile(fileName =>
                fileName.Contains("N-DWG自動ツール", StringComparison.OrdinalIgnoreCase) ||
                fileName.Contains("N-DWG Auto Tool", StringComparison.OrdinalIgnoreCase));
        }

        private string? FindFile(Func<string, bool> match)
        {
            try
            {
                var excelFiles = GetAllExcelFiles(_rootFolder);
                return excelFiles.FirstOrDefault(match);
            }
            catch
            {
                return null;
            }
        }

        private static List<string> GetAllExcelFiles(string rootFolder)
        {
            var xlsxFiles = Directory.GetFiles(rootFolder, "*.xlsx", SearchOption.AllDirectories);
            var xlsmFiles = Directory.GetFiles(rootFolder, "*.xlsm", SearchOption.AllDirectories);

            return xlsxFiles
                .Concat(xlsmFiles)
                .ToList();
        }
    }
}