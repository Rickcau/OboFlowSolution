namespace OboGraphApi.Models
{
    public class Job
    {
        public Guid JobId { get; set; }
        public JobStatus Status { get; set; }
        public DateTime SubmittedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserToken { get; set; } = string.Empty;
        public SharePointRetrievalRequest Request { get; set; } = null!;
        public object? Result { get; set; }
        public string? Error { get; set; }
    }

    public enum JobStatus
    {
        Pending,
        Running,
        Completed,
        Failed
    }
}
