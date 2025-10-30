namespace DocumentService.ModelClasses
{
    public class ErrorLog
    {
        public long Id { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string ErrorMessage { get; set; } = string.Empty;
        public string? AttemptedNumber { get; set; }
        public string? AttemptedDetail { get; set; }
    }
}
