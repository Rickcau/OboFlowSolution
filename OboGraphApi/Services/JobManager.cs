using System.Collections.Concurrent;
using Microsoft.Identity.Client;
using OboGraphApi.Models;

namespace OboGraphApi.Services
{
    public class JobManager
    {
        private readonly ConcurrentDictionary<Guid, Job> _jobs = new();
        private readonly ILogger<JobManager> _logger;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;

        public JobManager(
            ILogger<JobManager> logger, 
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory)
        {
            _logger = logger;
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
        }

        public Job CreateJob(SharePointRetrievalRequest request, string userId, string userToken)
        {
            var job = new Job
            {
                JobId = Guid.NewGuid(),
                Status = JobStatus.Pending,
                SubmittedAt = DateTime.UtcNow,
                UserId = userId,
                UserToken = userToken,
                Request = request
            };

            _jobs.TryAdd(job.JobId, job);
            _logger.LogInformation($"Created job {job.JobId} for user {userId}");

            // Start processing in background
            _ = Task.Run(() => ProcessJobAsync(job.JobId));

            return job;
        }

        public Job? GetJob(Guid jobId)
        {
            _jobs.TryGetValue(jobId, out var job);
            return job;
        }

        public IEnumerable<Job> GetAllJobs()
        {
            return _jobs.Values;
        }

        public bool ResumeJob(Guid jobId, string freshUserToken)
        {
            if (!_jobs.TryGetValue(jobId, out var job))
            {
                _logger.LogError($"Job {jobId} not found for resume");
                return false;
            }

            if (job.Status != JobStatus.Failed || !job.Error!.Contains("TokenExpired"))
            {
                _logger.LogWarning($"Job {jobId} cannot be resumed. Status: {job.Status}, Error: {job.Error}");
                return false;
            }

            _logger.LogInformation($"Resuming job {jobId} with fresh token");
            
            // Update job with fresh token
            job.UserToken = freshUserToken;
            job.Status = JobStatus.Pending;
            job.Error = null;
            job.CompletedAt = null;

            // Reset simulation flags to prevent re-triggering expiration
            job.Request.SimulateTokenExpiration = false;
            job.Request.DelayProcessingSeconds = 0;

            // Restart processing in background
            _ = Task.Run(() => ProcessJobAsync(job.JobId));

            return true;
        }

        private async Task ProcessJobAsync(Guid jobId)
        {
            if (!_jobs.TryGetValue(jobId, out var job))
            {
                _logger.LogError($"Job {jobId} not found");
                return;
            }

            try
            {
                _logger.LogInformation($"Processing job {jobId}");
                job.Status = JobStatus.Running;

                // Simulate delay if requested
                if (job.Request.DelayProcessingSeconds > 0)
                {
                    _logger.LogInformation($"Delaying job {jobId} for {job.Request.DelayProcessingSeconds} seconds");
                    await Task.Delay(TimeSpan.FromSeconds(job.Request.DelayProcessingSeconds));
                }

                // Simulate token expiration if requested
                if (job.Request.SimulateTokenExpiration)
                {
                    _logger.LogWarning($"Simulating token expiration for job {jobId}");
                    job.Status = JobStatus.Failed;
                    job.CompletedAt = DateTime.UtcNow;
                    job.Error = "TokenExpired: The user token has expired. Use the /resume endpoint with a fresh token to retry this job.";
                    _logger.LogError($"Job {jobId} failed due to simulated token expiration");
                    return;
                }

                // Get token for Microsoft Graph using OBO flow
                var graphToken = await GetGraphApiTokenAsync(job.UserToken);

                // Call Graph API
                var result = await CallGraphApiAsync(graphToken, job.Request);

                // Update job as completed
                job.Status = JobStatus.Completed;
                job.CompletedAt = DateTime.UtcNow;
                job.Result = result;

                _logger.LogInformation($"Job {jobId} completed successfully");
            }
            catch (MsalException msalEx)
            {
                _logger.LogError($"MSAL Error processing job {jobId}: {msalEx.Message}");
                job.Status = JobStatus.Failed;
                job.CompletedAt = DateTime.UtcNow;
                job.Error = $"Authentication error: {msalEx.Message}";
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error processing job {jobId}: {ex.Message}");
                job.Status = JobStatus.Failed;
                job.CompletedAt = DateTime.UtcNow;
                job.Error = $"Processing error: {ex.Message}";
            }
        }

        public async Task<object> ExecuteSyncAsync(SharePointRetrievalRequest request, string userToken)
        {
            // Check for simulation before processing
            if (request.SimulateTokenExpiration)
            {
                _logger.LogWarning("Simulating token expiration in synchronous execution");
                throw new InvalidOperationException("TokenExpired: The user token has expired. This is a simulated error for testing purposes.");
            }

            // Simulate delay if requested
            if (request.DelayProcessingSeconds > 0)
            {
                _logger.LogInformation($"Delaying synchronous execution for {request.DelayProcessingSeconds} seconds");
                await Task.Delay(TimeSpan.FromSeconds(request.DelayProcessingSeconds));
            }

            // Get token for Microsoft Graph using OBO flow
            var graphToken = await GetGraphApiTokenAsync(userToken);

            // Call Graph API
            var result = await CallGraphApiAsync(graphToken, request);

            return result;
        }

        private async Task<string> GetGraphApiTokenAsync(string userToken)
        {
            var clientId = _configuration["AzureAd:ClientId"];
            var clientSecret = _configuration["AzureAd:ClientSecret"];
            var tenantId = _configuration["AzureAd:TenantId"];

            var scopes = new[] { "https://graph.microsoft.com/.default" };

            var app = ConfidentialClientApplicationBuilder
                .Create(clientId)
                .WithClientSecret(clientSecret)
                .WithAuthority(new Uri($"https://login.microsoftonline.com/{tenantId}"))
                .Build();

            var userAssertion = new UserAssertion(userToken);
            var result = await app.AcquireTokenOnBehalfOf(scopes, userAssertion)
                .ExecuteAsync();

            _logger.LogInformation("Successfully obtained token for Graph API");
            return result.AccessToken;
        }

        private async Task<object> CallGraphApiAsync(string accessToken, SharePointRetrievalRequest request)
        {
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            string graphApiUrl;
            
            // Use URL-based query if SiteUrl and FolderPath are provided
            if (!string.IsNullOrEmpty(request.SiteUrl) && !string.IsNullOrEmpty(request.FolderPath))
            {
                // Extract host and site path from SiteUrl
                var uri = new Uri(request.SiteUrl);
                var host = uri.Host;
                var sitePath = uri.AbsolutePath;
                
                // First, get the site to access its drive
                // Format: /sites/{hostname}:{siteRelativePath}
                var siteUrl = $"https://graph.microsoft.com/v1.0/sites/{host}:{sitePath}";
                _logger.LogInformation($"Getting site info from: {siteUrl}");
                
                var siteResponse = await httpClient.GetAsync(siteUrl);
                if (!siteResponse.IsSuccessStatusCode)
                {
                    var siteError = await siteResponse.Content.ReadAsStringAsync();
                    _logger.LogError($"Failed to get site: {siteResponse.StatusCode} - {siteError}");
                    throw new HttpRequestException($"Failed to get site: {siteResponse.StatusCode} - {siteError}");
                }
                
                var siteContent = await siteResponse.Content.ReadAsStringAsync();
                var siteDoc = System.Text.Json.JsonDocument.Parse(siteContent);
                var siteId = siteDoc.RootElement.GetProperty("id").GetString();
                
                _logger.LogInformation($"Got site ID: {siteId}");
                
                // Now access the folder using the drive
                // The FolderPath should be relative to the document library root
                // For example: "/Documents/Tax Notices" or "/Tax Notices"
                // We need to extract just the folder name(s) after the library name
                var folderPath = request.FolderPath.TrimStart('/');
                
                // Remove common document library prefixes
                if (folderPath.StartsWith("Documents/", StringComparison.OrdinalIgnoreCase))
                {
                    folderPath = folderPath.Substring("Documents/".Length);
                }
                else if (folderPath.StartsWith("Shared Documents/", StringComparison.OrdinalIgnoreCase))
                {
                    folderPath = folderPath.Substring("Shared Documents/".Length);
                }
                
                // Build the URL to get folder contents
                // Format: /sites/{site-id}/drive/root/children (for root) or
                //         /sites/{site-id}/drive/root:/{path}:/children (for subfolder)
                if (string.IsNullOrEmpty(folderPath))
                {
                    // Root of the document library
                    graphApiUrl = $"https://graph.microsoft.com/v1.0/sites/{siteId}/drive/root/children";
                }
                else
                {
                    // Subfolder - use path-based access
                    graphApiUrl = $"https://graph.microsoft.com/v1.0/sites/{siteId}/drive/root:/{folderPath}:/children";
                }
                
                _logger.LogInformation($"Original Folder Path: {request.FolderPath}");
                _logger.LogInformation($"Relative Folder Path: {folderPath}");
            }
            // Fall back to ID-based query for backward compatibility
            else if (!string.IsNullOrEmpty(request.SiteId) && !string.IsNullOrEmpty(request.ListId) && !string.IsNullOrEmpty(request.ItemId))
            {
                graphApiUrl = $"https://graph.microsoft.com/v1.0/sites/{request.SiteId}/lists/{request.ListId}/items/{request.ItemId}";
                _logger.LogInformation($"Using ID-based query for item: {request.ItemId}");
            }
            else
            {
                throw new ArgumentException("Request must include either (SiteUrl + FolderPath) or (SiteId + ListId + ItemId)");
            }

            _logger.LogInformation($"Calling Graph API: {graphApiUrl}");

            var response = await httpClient.GetAsync(graphApiUrl);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("Successfully retrieved data from SharePoint");
                return System.Text.Json.JsonSerializer.Deserialize<object>(content) ?? new { };
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"Graph API call failed: {response.StatusCode} - {errorContent}");
                throw new HttpRequestException($"Failed to retrieve data: {response.StatusCode} - {errorContent}");
            }
        }
    }
}
