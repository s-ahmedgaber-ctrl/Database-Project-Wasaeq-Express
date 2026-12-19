namespace Wasaeq_Express_GUI.Data
{
    /// <summary>The same upload checks everywhere a client uploads a file (wizard step 3 and Edit request).</summary>
    public static class UploadRules
    {
        public const long MaxBytes = 5 * 1024 * 1024;   // 5 MB
        public static readonly string[] Allowed = { ".pdf", ".jpg", ".jpeg", ".png" };

        /// <summary>Returns an error message, or null if the file is acceptable.</summary>
        public static string? Check(IFormFile file)
        {
            string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!Allowed.Contains(ext)) return $"\"{file.FileName}\": only PDF, JPG or PNG files are accepted.";
            if (file.Length > MaxBytes) return $"\"{file.FileName}\" is larger than 5 MB.";
            if (!ContentMatches(file, ext)) return $"\"{file.FileName}\" is not a real {ext.TrimStart('.').ToUpper()} file.";
            return null;
        }

        /// <summary>Value for ATTACHMENT.file_type: PDF | JPG | JPEG | PNG.</summary>
        public static string FileType(string fileName)
        {
            string ext = Path.GetExtension(fileName).ToLowerInvariant();
            return ext == ".jpeg" ? "JPEG" : ext.TrimStart('.').ToUpper();
        }

        /// <summary>Checks the first bytes, so a renamed .exe or .txt cannot pass as a PDF or image.</summary>
        private static bool ContentMatches(IFormFile file, string ext)
        {
            var head = new byte[8];
            using (var s = file.OpenReadStream())
                s.ReadExactly(head, 0, (int)Math.Min(8, file.Length));

            return ext switch
            {
                ".pdf" => head[0] == 0x25 && head[1] == 0x50 && head[2] == 0x44 && head[3] == 0x46,   // %PDF
                ".png" => head[0] == 0x89 && head[1] == 0x50 && head[2] == 0x4E && head[3] == 0x47,   // .PNG
                _ => head[0] == 0xFF && head[1] == 0xD8                                               // JPEG
            };
        }
    }
}
