using System.IO;

namespace NDwgAutoTool.Services
{
    public class FileFinderService
    {
        private static readonly object _lock = new object();

        private static string? _cachedRootFolder;
        private static string? _cachedBomFile;
        private static string? _cachedWorkListFile;
        private static string? _cachedNotesFile;
        private static string? _cachedForm3Folder;

        public string GetRootFolder()
        {
            lock (_lock)
            {
                if (!string.IsNullOrWhiteSpace(_cachedRootFolder) && Directory.Exists(_cachedRootFolder))
                    return _cachedRootFolder;

                string exeFolder = AppDomain.CurrentDomain.BaseDirectory;
                string configPath = Path.Combine(exeFolder, "NetworkRootPath.txt");

                if (File.Exists(configPath))
                {
                    string configuredRoot = File.ReadAllText(configPath).Trim();

                    if (!string.IsNullOrWhiteSpace(configuredRoot) && Directory.Exists(configuredRoot))
                    {
                        _cachedRootFolder = configuredRoot;
                        return _cachedRootFolder;
                    }
                }

                // fallback: local exe folder
                _cachedRootFolder = exeFolder;
                return _cachedRootFolder;
            }
        }

        public void RefreshCache()
        {
            lock (_lock)
            {
                _cachedRootFolder = null;
                _cachedBomFile = null;
                _cachedWorkListFile = null;
                _cachedNotesFile = null;
                _cachedForm3Folder = null;
            }
        }

        public string? FindBomFile()
        {
            lock (_lock)
            {
                if (IsValidFile(_cachedBomFile))
                    return _cachedBomFile;

                string root = GetRootFolder();
                _cachedBomFile = FindFile(root, fileName =>
                    fileName.Contains("部品表", StringComparison.OrdinalIgnoreCase) ||
                    fileName.Contains("PARTS LIST", StringComparison.OrdinalIgnoreCase));

                return _cachedBomFile;
            }
        }

        public string? FindWorkListFile()
        {
            lock (_lock)
            {
                if (IsValidFile(_cachedWorkListFile))
                    return _cachedWorkListFile;

                string root = GetRootFolder();
                _cachedWorkListFile = FindFile(root, fileName =>
                    fileName.EndsWith("WORK_LIST.xlsx", StringComparison.OrdinalIgnoreCase) ||
                    fileName.EndsWith("WORK_LIST.xlsm", StringComparison.OrdinalIgnoreCase) ||
                    fileName.Contains("WORK_LIST", StringComparison.OrdinalIgnoreCase));

                return _cachedWorkListFile;
            }
        }

        public string? FindNotesFile()
        {
            lock (_lock)
            {
                if (IsValidFile(_cachedNotesFile))
                    return _cachedNotesFile;

                string root = GetRootFolder();
                _cachedNotesFile = FindFile(root, fileName =>
                    fileName.Contains("N-DWG自動ツール", StringComparison.OrdinalIgnoreCase) ||
                    fileName.Contains("N-DWG Auto Tool", StringComparison.OrdinalIgnoreCase));

                return _cachedNotesFile;
            }
        }

        public string? FindForm3Folder()
        {
            lock (_lock)
            {
                if (IsValidDirectory(_cachedForm3Folder))
                    return _cachedForm3Folder;

                string root = GetRootFolder();
                _cachedForm3Folder = FindDirectory(root, folderName =>
                    folderName.Equals("FORM3", StringComparison.OrdinalIgnoreCase) ||
                    folderName.Equals("FORM 3", StringComparison.OrdinalIgnoreCase));

                return _cachedForm3Folder;
            }
        }

        private static bool IsValidFile(string? path)
        {
            return !string.IsNullOrWhiteSpace(path) && File.Exists(path);
        }

        private static bool IsValidDirectory(string? path)
        {
            return !string.IsNullOrWhiteSpace(path) && Directory.Exists(path);
        }

        private static string? FindFile(string rootFolder, Func<string, bool> match)
        {
            try
            {
                var excelFiles = GetAllExcelFiles(rootFolder);
                return excelFiles.FirstOrDefault(path => match(Path.GetFileName(path)));
            }
            catch
            {
                return null;
            }
        }

        private static string? FindDirectory(string rootFolder, Func<string, bool> match)
        {
            try
            {
                var dirs = Directory.GetDirectories(rootFolder, "*", SearchOption.AllDirectories);
                return dirs.FirstOrDefault(path => match(Path.GetFileName(path)));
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