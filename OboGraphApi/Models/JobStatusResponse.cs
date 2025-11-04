namespace OboGraphApi.Models
{
    public class JobStatusResponse
    {
        public Guid JobId { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public object? Result { get; set; }
        public string? Error { get; set; }
    }
}
