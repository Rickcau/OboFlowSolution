namespace OboGraphApi.Models
{
    public class JobSubmitResponse
    {
        public Guid JobId { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
    }
}
