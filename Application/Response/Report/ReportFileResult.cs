namespace Application.Response.Report
{
    public sealed class ReportFileResult
    {
        public byte[] Content { get; set; } = [];
        public string ContentType { get; set; } = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        public string FileName { get; set; } = string.Empty;
    }
}
