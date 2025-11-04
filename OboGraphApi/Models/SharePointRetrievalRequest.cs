namespace OboGraphApi.Models
{
    public class SharePointRetrievalRequest
    {
        // Legacy properties for backward compatibility
        public string? SiteId { get; set; }
        public string? ListId { get; set; }
        public string? ItemId { get; set; }
        
        // Modern properties for URL-based access
        public string? SiteUrl { get; set; }
        public string? FolderPath { get; set; }
        
        // Token expiration simulation properties
        public bool SimulateTokenExpiration { get; set; } = false;
        public int DelayProcessingSeconds { get; set; } = 0;
    }
}