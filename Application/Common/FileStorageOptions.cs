namespace Application.Common
{
    public class FileStorageOptions
    {
        public string RootPath { get; set; } = "uploads";
        public int MaxFileSizeMb { get; set; } = 20;
        public string[] AllowedExtensions { get; set; } =
        [
            ".pdf",
            ".doc",
            ".docx",
            ".xls",
            ".xlsx",
            ".jpg",
            ".jpeg",
            ".png"
        ];
    }
}
