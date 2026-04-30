using System.IO;
using System.Text.RegularExpressions;

namespace NDwgAutoTool.Services
{
    public class NoteBlockLibraryService
    {
        private const string BlockFolderPath = @"L:\PROJECT\N-panel DWG-task\TOOLS\N-DWG Note block";

        public List<string> GetOptionalBlockFileNames()
        {
            if (!Directory.Exists(BlockFolderPath))
                throw new Exception($"Block folder not found: {BlockFolderPath}");

            return Directory.GetFiles(BlockFolderPath, "*.SLDBLK", SearchOption.TopDirectoryOnly)
                .Select(f => Path.GetFileName(f))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)
                .Where(name =>
                    !name.StartsWith("A305_", StringComparison.OrdinalIgnoreCase) &&
                    !name.StartsWith("ICE_", StringComparison.OrdinalIgnoreCase) &&
                    !name.StartsWith("787_", StringComparison.OrdinalIgnoreCase))
                .OrderBy(name => name)
                .ToList();
        }


        public string GetBlockFileByName(string blockFileName)
        {
            if (string.IsNullOrWhiteSpace(blockFileName))
                throw new Exception("Block file name is empty.");

            if (!Directory.Exists(BlockFolderPath))
                throw new Exception($"Block folder not found: {BlockFolderPath}");

            var match = Directory.GetFiles(BlockFolderPath, "*.SLDBLK", SearchOption.TopDirectoryOnly)
                .FirstOrDefault(f => string.Equals(Path.GetFileName(f), blockFileName, StringComparison.OrdinalIgnoreCase));

            if (string.IsNullOrWhiteSpace(match))
                throw new Exception($"Block file not found: {blockFileName}");

            return match;
        }

        //public string GetBlockFileByName(string blockFileName)
        //{
        //    if (string.IsNullOrWhiteSpace(blockFileName))
        //        throw new Exception("Block file name is empty.");

        //    if (!Directory.Exists(BlockFolderPath))
        //        throw new Exception($"Block folder not found: {BlockFolderPath}");

        //    var match = Directory.GetFiles(BlockFolderPath, "*.SLDBLK", SearchOption.TopDirectoryOnly)
        //        .FirstOrDefault(f => string.Equals(Path.GetFileName(f), blockFileName, StringComparison.OrdinalIgnoreCase));

        //    if (string.IsNullOrWhiteSpace(match))
        //        throw new Exception($"Block file not found: {blockFileName}");

        //    return match;
        //}


        public string FindMatchingBlockFile(string projectCode, List<string> requiredCodes)
        {
            if (string.IsNullOrWhiteSpace(projectCode))
                throw new Exception("Project code is empty.");

            if (requiredCodes == null || requiredCodes.Count == 0)
                throw new Exception("Required note codes are empty.");

            if (!Directory.Exists(BlockFolderPath))
                throw new Exception($"Block folder not found: {BlockFolderPath}");

            var files = Directory.GetFiles(BlockFolderPath, "*.SLDBLK", SearchOption.TopDirectoryOnly)
                .Where(f => Path.GetFileNameWithoutExtension(f)
                    .StartsWith(projectCode + "_", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (files.Count == 0)
                throw new Exception($"No .SLDBLK files found for project '{projectCode}' in block folder.");

            var requiredSet = new HashSet<string>(requiredCodes, StringComparer.OrdinalIgnoreCase);

            foreach (var file in files)
            {
                string fileName = Path.GetFileNameWithoutExtension(file);
                var fileCodes = ParseCodesFromFileName(fileName);
                var fileSet = new HashSet<string>(fileCodes, StringComparer.OrdinalIgnoreCase);

                if (requiredSet.SetEquals(fileSet))
                    return file;
            }

            throw new Exception(
                $"No exact matching .SLDBLK found for project '{projectCode}' and notes [{string.Join(", ", requiredCodes)}].");
        }

        public List<string> ExpandExcelNoteTokens(List<string> rawTokens)
        {
            var result = new List<string>();

            foreach (var token in rawTokens)
            {
                if (string.IsNullOrWhiteSpace(token))
                    continue;

                string t = token.Trim().ToUpper();

                if (t == "AAG01_T01")
                {
                    result.Add("G01");
                    result.Add("T01");
                    continue;
                }

                if (Regex.IsMatch(t, @"^(G\d+|T\d+|B\d+|SE\d+)$", RegexOptions.IgnoreCase))
                {
                    result.Add(t);
                }
            }

            return result
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private List<string> ParseCodesFromFileName(string fileNameWithoutExtension)
        {
            return fileNameWithoutExtension
                .Split(new[] { '_', '-', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim().ToUpper())
                .Where(x => Regex.IsMatch(x, @"^(G\d+|T\d+|B\d+|SE\d+)$", RegexOptions.IgnoreCase))
                .ToList();
        }
    }
}