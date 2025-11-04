using Microsoft.Identity.Client;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;
using System.Net.Http.Json;

// Top-level program entry point
Console.Clear();
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n" + new string('─', 70));
Console.WriteLine("    Azure AD Authentication & OBO Flow Demonstration");
Console.WriteLine(new string('─', 70));
Console.ResetColor();
Console.WriteLine();

IConfiguration configuration;
AppSettings settings;
string? cachedBearerToken = null;
string? lastSubmittedJobId = null;

try
{
    // Load configuration from appsettings.json and appsettings.Local.json
    LoadConfiguration();

    // Display loaded configuration (masked)
    DisplayConfiguration();

    // Main menu loop
    await RunMenuAsync();
}
catch (FileNotFoundException)
{
    Console.WriteLine("✗ Configuration Error: appsettings.json or appsettings.Local.json not found");
    Console.WriteLine("  Please ensure configuration files exist in the application directory");
}
catch (InvalidOperationException configEx)
{
    Console.WriteLine($"✗ Configuration Error: {configEx.Message}");
    Console.WriteLine("  Please check your appsettings.Local.json file");
}
catch (Exception ex)
{
    Console.WriteLine($"✗ Unexpected Error: {ex.Message}");
    Console.WriteLine($"  Stack Trace: {ex.StackTrace}");
}

Console.WriteLine("\nPress any key to exit...");
Console.ReadKey();

// Local functions

/// <summary>
/// Main menu loop - displays menu options and handles user input
/// </summary>
async Task RunMenuAsync()
{
    bool exitRequested = false;

    while (!exitRequested)
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(new string('─', 70));
        Console.WriteLine("  MENU OPTIONS");
        Console.WriteLine(new string('─', 70));
        Console.ResetColor();
        
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write("  [1]");
        Console.ResetColor();
        Console.WriteLine(" Test API Health (No Authentication)");
        
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write("  [2]");
        Console.ResetColor();
        Console.WriteLine(" Authenticate User and Get Bearer Token");
        
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write("  [3]");
        Console.ResetColor();
        Console.WriteLine(" Submit Job to /api/OboGraph/submit");
        
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write("  [4]");
        Console.ResetColor();
        Console.WriteLine(" Check Job Status");
        
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write("  [5]");
        Console.ResetColor();
        Console.WriteLine(" Simulate Token Expiration");
        
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.Write("  [6]");
        Console.ResetColor();
        Console.WriteLine(" Submit Sync (Debug Mode)");
        
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(new string('─', 70));
        Console.ResetColor();
        
        Console.ForegroundColor = ConsoleColor.Red;
        Console.Write("  [0]");
        Console.ResetColor();
        Console.WriteLine(" Exit");
        
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(new string('─', 70));
        Console.ResetColor();
        
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write("\n  Select an option (0-6): ");
        Console.ResetColor();

        var input = Console.ReadLine();

        Console.WriteLine(); // Add blank line for readability

        switch (input)
        {
            case "1":
                await TestApiHealthAsync();
                break;

            case "2":
                await AuthenticateAndGetTokenAsync();
                break;

            case "3":
                await SubmitJobAsync();
                break;

            case "4":
                await CheckJobStatusAsync();
                break;

            case "5":
                await SimulateTokenExpirationAsync();
                break;

            case "6":
                await SubmitJobSyncAsync();
                break;

            case "0":
                exitRequested = true;
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("👋 Exiting application...");
                Console.ResetColor();
                break;

            default:
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("✗ Invalid option. Please select 0-6.");
                Console.ResetColor();
                break;
        }

        if (!exitRequested)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("\n⏎ Press any key to continue...");
            Console.ResetColor();
            Console.ReadKey();
            Console.Clear();
        }
    }
}

/// <summary>
/// Menu Option 1: Test API Health endpoint (no authentication required)
/// </summary>
async Task TestApiHealthAsync()
{
    Console.WriteLine("=== Testing API Health Endpoint ===\n");

    try
    {
        using (var httpClient = new HttpClient())
        {
            // Try HTTPS first, then HTTP
            string[] baseUrls = { "https://localhost:7049", "http://localhost:5000" };
            bool success = false;

            foreach (var baseUrl in baseUrls)
            {
                try
                {
                    var healthUrl = $"{baseUrl}/api/OboGraph/health";
                    Console.WriteLine($"Attempting: {healthUrl}");

                    var response = await httpClient.GetAsync(healthUrl);

                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        Console.WriteLine($"✓ Health check successful!");
                        Console.WriteLine($"  Status Code: {response.StatusCode}");
                        Console.WriteLine($"  Response: {content}");
                        success = true;
                        break;
                    }
                }
                catch (HttpRequestException)
                {
                    Console.WriteLine($"  Could not connect to {baseUrl}");
                    continue;
                }
            }

            if (!success)
            {
                Console.WriteLine("✗ Could not reach the API health endpoint on any URL");
                Console.WriteLine("  Make sure the OboGraphApi2 service is running");
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"✗ Error testing health endpoint: {ex.Message}");
    }
}

/// <summary>
/// Menu Option 2: Authenticate and get bearer token
/// </summary>
async Task AuthenticateAndGetTokenAsync()
{
    Console.WriteLine("=== Authenticating User ===\n");

    try
    {
        Console.WriteLine("Authenticating with Azure AD...");
        cachedBearerToken = await GetBearerTokenAsync();
        
        Console.WriteLine($"✓ Successfully obtained bearer token");
        Console.WriteLine($"  Token (first 20 chars): {cachedBearerToken.Substring(0, Math.Min(20, cachedBearerToken.Length))}...");
        Console.WriteLine($"  Token stored for use in option 3");
    }
    catch (MsalException msalEx)
    {
        Console.WriteLine($"✗ Authentication Error: {msalEx.Message}");
        Console.WriteLine($"  Error Code: {msalEx.ErrorCode}");
        cachedBearerToken = null;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"✗ Unexpected Error: {ex.Message}");
        cachedBearerToken = null;
    }
}

/// <summary>
/// Menu Option 3: Submit a job to the async API
/// </summary>
async Task SubmitJobAsync()
{
    Console.WriteLine("=== Submitting Job to /api/OboGraph/submit ===");

    if (string.IsNullOrEmpty(cachedBearerToken))
    {
        Console.WriteLine("✗ No bearer token available!");
        Console.WriteLine("  Please select option 2 to authenticate first");
        return;
    }

    try
    {
        using (var httpClient = new HttpClient())
        {
            string[] baseUrls = { "https://localhost:7049", "http://localhost:5000" };
            bool success = false;

            foreach (var baseUrl in baseUrls)
            {
                try
                {
                    httpClient.BaseAddress = new Uri(baseUrl);
                    httpClient.DefaultRequestHeaders.Accept.Clear();
                    httpClient.DefaultRequestHeaders.Accept.Add(
                        new MediaTypeWithQualityHeaderValue("application/json"));
                    httpClient.DefaultRequestHeaders.Authorization = 
                        new AuthenticationHeaderValue("Bearer", cachedBearerToken);

                    var requestPayload = new
                    {
                        SiteUrl = settings.SharePoint.SiteUrl,
                        FolderPath = settings.SharePoint.FolderPath,
                        SimulateTokenExpiration = false,
                        DelayProcessingSeconds = 0
                    };

                    var endpoint = "/api/OboGraph/submit";
                    Console.WriteLine($"\n  Attempting: {baseUrl}{endpoint}");
                    Console.WriteLine($"  Request payload: {System.Text.Json.JsonSerializer.Serialize(requestPayload)}");

                    var response = await httpClient.PostAsJsonAsync(endpoint, requestPayload);

                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        Console.WriteLine($"\n✓ Job submitted successfully!");
                        Console.WriteLine($"  Status Code: {response.StatusCode}");
                        Console.WriteLine($"\n  Response:");
                        
                        // Parse and display the response
                        var jsonDoc = System.Text.Json.JsonDocument.Parse(content);
                        if (jsonDoc.RootElement.TryGetProperty("jobId", out var jobIdElement))
                        {
                            lastSubmittedJobId = jobIdElement.GetString();
                            Console.WriteLine($"  Job ID: {lastSubmittedJobId}");
                        }
                        if (jsonDoc.RootElement.TryGetProperty("status", out var statusElement))
                        {
                            Console.WriteLine($"  Status: {statusElement.GetString()}");
                        }
                        if (jsonDoc.RootElement.TryGetProperty("message", out var messageElement))
                        {
                            Console.WriteLine($"  Message: {messageElement.GetString()}");
                        }
                        if (jsonDoc.RootElement.TryGetProperty("submittedAt", out var submittedAtElement))
                        {
                            Console.WriteLine($"  Submitted At: {submittedAtElement.GetString()}");
                        }
                        
                        Console.WriteLine($"\n  💡 Use Option 4 to check the job status");
                        success = true;
                        break;
                    }
                    else
                    {
                        var errorContent = await response.Content.ReadAsStringAsync();
                        Console.WriteLine($"✗ Job submission failed on {baseUrl}");
                        Console.WriteLine($"  Status Code: {response.StatusCode}");
                        Console.WriteLine($"  Error: {errorContent}");
                    }
                }
                catch (HttpRequestException)
                {
                    Console.WriteLine($"  Could not connect to {baseUrl}");
                    continue;
                }
            }

            if (!success)
            {
                Console.WriteLine("✗ Could not successfully submit job on any URL");
                Console.WriteLine("  Make sure the OboGraphApi2 service is running");
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"✗ Unexpected Error: {ex.Message}");
    }
}

/// <summary>
/// Menu Option 4: Check the status of a submitted job
/// </summary>
async Task CheckJobStatusAsync()
{
    Console.WriteLine("=== Checking Job Status ===");

    string? jobIdToCheck = lastSubmittedJobId;

    // If no cached job ID, prompt user
    if (string.IsNullOrEmpty(jobIdToCheck))
    {
        Console.Write("\nEnter Job ID to check (or press Enter to cancel): ");
        jobIdToCheck = Console.ReadLine()?.Trim();
        
        if (string.IsNullOrEmpty(jobIdToCheck))
        {
            Console.WriteLine("✗ No Job ID provided. Operation cancelled.");
            return;
        }
    }
    else
    {
        Console.WriteLine($"\nUsing last submitted Job ID: {jobIdToCheck}");
        Console.Write("Press Enter to continue or type a different Job ID: ");
        var userInput = Console.ReadLine()?.Trim();
        if (!string.IsNullOrEmpty(userInput))
        {
            jobIdToCheck = userInput;
        }
    }

    try
    {
        using (var httpClient = new HttpClient())
        {
            string[] baseUrls = { "https://localhost:7049", "http://localhost:5000" };
            bool success = false;

            foreach (var baseUrl in baseUrls)
            {
                try
                {
                    var statusUrl = $"{baseUrl}/api/OboGraph/status/{jobIdToCheck}";
                    Console.WriteLine($"\n  Attempting: {statusUrl}");

                    var response = await httpClient.GetAsync(statusUrl);

                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        Console.WriteLine($"\n✓ Job status retrieved successfully!");
                        Console.WriteLine($"  Status Code: {response.StatusCode}");
                        Console.WriteLine($"\n  Job Status Details:");
                        
                        // Parse and display the status response
                        var jsonDoc = System.Text.Json.JsonDocument.Parse(content);
                        
                        if (jsonDoc.RootElement.TryGetProperty("jobId", out var jobIdElement))
                        {
                            Console.WriteLine($"  Job ID: {jobIdElement.GetString()}");
                        }
                        if (jsonDoc.RootElement.TryGetProperty("status", out var statusElement))
                        {
                            var status = statusElement.GetString();
                            Console.WriteLine($"  Status: {status}");
                            
                            // Add visual indicator for status
                            var statusIcon = status switch
                            {
                                "Completed" => "✓",
                                "Running" => "⟳",
                                "Pending" => "⏳",
                                "Failed" => "✗",
                                _ => "•"
                            };
                            Console.WriteLine($"  {statusIcon} Current State: {status}");
                        }
                        if (jsonDoc.RootElement.TryGetProperty("submittedAt", out var submittedAtElement))
                        {
                            Console.WriteLine($"  Submitted At: {submittedAtElement.GetString()}");
                        }
                        if (jsonDoc.RootElement.TryGetProperty("completedAt", out var completedAtElement))
                        {
                            Console.WriteLine($"  Completed At: {completedAtElement.GetString()}");
                        }
                        if (jsonDoc.RootElement.TryGetProperty("error", out var errorElement))
                        {
                            var error = errorElement.GetString();
                            if (!string.IsNullOrEmpty(error))
                            {
                                Console.WriteLine($"  ✗ Error: {error}");
                            }
                        }
                        if (jsonDoc.RootElement.TryGetProperty("result", out var resultElement))
                        {
                            Console.WriteLine($"\n  Result:");
                            Console.WriteLine($"  {resultElement.GetRawText()}");
                        }
                        
                        success = true;
                        break;
                    }
                    else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                        Console.WriteLine($"✗ Job not found: {jobIdToCheck}");
                        Console.WriteLine($"  The Job ID may be incorrect or the job may have expired");
                        success = true; // Don't try other URLs for 404
                        break;
                    }
                    else
                    {
                        var errorContent = await response.Content.ReadAsStringAsync();
                        Console.WriteLine($"✗ Status check failed on {baseUrl}");
                        Console.WriteLine($"  Status Code: {response.StatusCode}");
                        Console.WriteLine($"  Error: {errorContent}");
                    }
                }
                catch (HttpRequestException)
                {
                    Console.WriteLine($"  Could not connect to {baseUrl}");
                    continue;
                }
            }

            if (!success)
            {
                Console.WriteLine("✗ Could not check job status on any URL");
                Console.WriteLine("  Make sure the OboGraphApi2 service is running");
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"✗ Unexpected Error: {ex.Message}");
    }
}

/// <summary>
/// Menu Option 5: Simulate token expiration scenario with OBO flow
/// </summary>
async Task SimulateTokenExpirationAsync()
{
    Console.WriteLine("=== Simulating Token Expiration Scenario ===\n");
    
    Console.WriteLine("📋 About this demonstration:");
    Console.WriteLine("   This simulates a token expiring during a delayed job operation.");
    Console.WriteLine("   Steps:");
    Console.WriteLine("   1. Authenticate and get initial token");
    Console.WriteLine("   2. Submit job with SimulateTokenExpiration=true");
    Console.WriteLine("   3. Job will delay 5 seconds, then fail with TokenExpired error");
    Console.WriteLine("   4. Authenticate again to get fresh token");
    Console.WriteLine("   5. Resume job with fresh token");
    Console.WriteLine("   6. Job completes successfully\n");
    
    try
    {
        // Step 1: Get initial token
        Console.WriteLine("Step 1: Authenticating to get initial token...");
        var initialToken = await GetBearerTokenAsync();
        Console.WriteLine($"✓ Got initial token (first 20 chars): {initialToken.Substring(0, Math.Min(20, initialToken.Length))}...\n");

        // Step 2: Submit job with simulation flags
        Console.WriteLine("Step 2: Submitting job with token expiration simulation...");
        var request = new
        {
            SiteUrl = settings.SharePoint.SiteUrl,
            FolderPath = settings.SharePoint.FolderPath,
            SimulateTokenExpiration = true,
            DelayProcessingSeconds = 5
        };

        string[] baseUrls = { "https://localhost:7049", "http://localhost:5000" };
        Guid? jobId = null;
        
        foreach (var baseUrl in baseUrls)
        {
            try
            {
                using (var httpClient = new HttpClient())
                {
                    httpClient.DefaultRequestHeaders.Authorization = 
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", initialToken);

                    var submitUrl = $"{baseUrl}/api/OboGraph/submit";
                    var jsonContent = new StringContent(
                        System.Text.Json.JsonSerializer.Serialize(request), 
                        System.Text.Encoding.UTF8, 
                        "application/json");

                    var response = await httpClient.PostAsync(submitUrl, jsonContent);
                    
                    if (response.IsSuccessStatusCode)
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();
                        using var jsonDoc = System.Text.Json.JsonDocument.Parse(responseBody);
                        
                        if (jsonDoc.RootElement.TryGetProperty("jobId", out var jobIdElement))
                        {
                            jobId = Guid.Parse(jobIdElement.GetString()!);
                            lastSubmittedJobId = jobId.Value.ToString();
                            Console.WriteLine($"✓ Job submitted: {jobId}");
                            Console.WriteLine($"  Waiting 7 seconds for job to fail with TokenExpired...\n");
                            break;
                        }
                    }
                }
            }
            catch (HttpRequestException)
            {
                continue;
            }
        }

        if (!jobId.HasValue)
        {
            Console.WriteLine("✗ Failed to submit job. Make sure OboGraphApi2 is running.");
            return;
        }

        // Step 3: Wait for job to fail
        await Task.Delay(7000); // Wait for delayed processing + failure

        Console.WriteLine("Step 3: Checking job status (expecting TokenExpired error)...");
        bool isExpired = false;
        
        foreach (var baseUrl in baseUrls)
        {
            try
            {
                using (var httpClient = new HttpClient())
                {
                    var statusUrl = $"{baseUrl}/api/OboGraph/status/{jobId}";
                    var response = await httpClient.GetAsync(statusUrl);
                    
                    if (response.IsSuccessStatusCode)
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();
                        using var jsonDoc = System.Text.Json.JsonDocument.Parse(responseBody);
                        
                        if (jsonDoc.RootElement.TryGetProperty("status", out var statusElement))
                        {
                            var status = statusElement.GetString();
                            Console.WriteLine($"  Job Status: {status}");
                        }
                        
                        if (jsonDoc.RootElement.TryGetProperty("error", out var errorElement))
                        {
                            var error = errorElement.GetString();
                            if (!string.IsNullOrEmpty(error) && error.Contains("TokenExpired"))
                            {
                                Console.WriteLine($"✓ Job failed as expected: {error}\n");
                                isExpired = true;
                            }
                        }
                        break;
                    }
                }
            }
            catch (HttpRequestException)
            {
                continue;
            }
        }

        if (!isExpired)
        {
            Console.WriteLine("✗ Job did not fail with TokenExpired error as expected.");
            return;
        }

        // Step 4: Get fresh token
        Console.WriteLine("Step 4: Getting fresh token to resume job...");
        var freshToken = await GetBearerTokenAsync();
        Console.WriteLine($"✓ Got fresh token (first 20 chars): {freshToken.Substring(0, Math.Min(20, freshToken.Length))}...\n");

        // Step 5: Resume job with fresh token
        Console.WriteLine("Step 5: Resuming job with fresh token...");
        bool resumed = false;
        
        foreach (var baseUrl in baseUrls)
        {
            try
            {
                using (var httpClient = new HttpClient())
                {
                    httpClient.DefaultRequestHeaders.Authorization = 
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", freshToken);

                    var resumeUrl = $"{baseUrl}/api/OboGraph/resume/{jobId}";
                    var response = await httpClient.PostAsync(resumeUrl, null);
                    
                    if (response.IsSuccessStatusCode)
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();
                        Console.WriteLine($"✓ Job resumed successfully");
                        Console.WriteLine($"  Response: {responseBody}");
                        Console.WriteLine($"  Waiting 3 seconds for processing...\n");
                        resumed = true;
                        break;
                    }
                    else
                    {
                        var errorContent = await response.Content.ReadAsStringAsync();
                        Console.WriteLine($"✗ Resume failed: {response.StatusCode}");
                        Console.WriteLine($"  Error: {errorContent}");
                    }
                }
            }
            catch (HttpRequestException)
            {
                continue;
            }
        }

        if (!resumed)
        {
            Console.WriteLine("✗ Failed to resume job.");
            return;
        }

        // Step 6: Check final status (with retry)
        Console.WriteLine("Step 6: Checking final job status...");
        
        var maxRetries = 3;
        var retryDelay = 2000; // 2 seconds between retries
        var finalSuccess = false;
        
        for (int retry = 0; retry < maxRetries && !finalSuccess; retry++)
        {
            if (retry > 0)
            {
                Console.WriteLine($"  Retry {retry}/{maxRetries - 1}...");
            }
            
            await Task.Delay(retryDelay);
            
            foreach (var baseUrl in baseUrls)
            {
                try
                {
                    using (var httpClient = new HttpClient())
                    {
                        var statusUrl = $"{baseUrl}/api/OboGraph/status/{jobId}";
                        var response = await httpClient.GetAsync(statusUrl);
                        
                        if (response.IsSuccessStatusCode)
                        {
                            var responseBody = await response.Content.ReadAsStringAsync();
                            using var jsonDoc = System.Text.Json.JsonDocument.Parse(responseBody);
                            
                            if (jsonDoc.RootElement.TryGetProperty("status", out var statusElement))
                            {
                                var status = statusElement.GetString();
                                
                                // If still running, continue retrying
                                if (status == "Running" || status == "Pending")
                                {
                                    Console.WriteLine($"  ⟳ Status: {status} (waiting...)");
                                    break; // Try again after delay
                                }
                                
                                // Job completed or failed
                                finalSuccess = true;
                                var icon = status == "Completed" ? "✓" : "✗";
                                Console.WriteLine($"  {icon} Status: {status}");
                                
                                if (jsonDoc.RootElement.TryGetProperty("error", out var errorElement))
                                {
                                    var error = errorElement.GetString();
                                    if (!string.IsNullOrEmpty(error))
                                    {
                                        Console.WriteLine($"  Error: {error}");
                                    }
                                }
                                if (jsonDoc.RootElement.TryGetProperty("result", out var resultElement))
                                {
                                    Console.WriteLine($"  Result: {resultElement.GetRawText()}");
                                }
                                
                                break; // Exit baseUrls loop
                            }
                        }
                    }
                }
                catch (HttpRequestException)
                {
                    continue;
                }
            }
        }
        
        if (finalSuccess)
        {
            Console.WriteLine("\n🎉 Token expiration simulation complete!");
            Console.WriteLine("   This demonstrates how the job-based architecture handles");
            Console.WriteLine("   expired tokens by allowing resume with fresh tokens.\n");
        }
        else
        {
            Console.WriteLine("\n✗ Job did not complete within expected time.");
            Console.WriteLine("   Check the API logs for more details.\n");
        }
    }
    catch (MsalException msalEx)
    {
        Console.WriteLine($"✗ Authentication Error: {msalEx.Message}");
        Console.WriteLine($"  Error Code: {msalEx.ErrorCode}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"✗ Unexpected Error: {ex.Message}");
    }
}

/// <summary>
/// Menu Option 6: Submit job synchronously for debugging (no background processing)
/// </summary>
async Task SubmitJobSyncAsync()
{
    Console.WriteLine("=== Submit Sync (Debug Mode) ===\n");

    if (string.IsNullOrEmpty(cachedBearerToken))
    {
        Console.WriteLine("✗ No bearer token available!");
        Console.WriteLine("  Please select option 2 to authenticate first");
        return;
    }

    Console.WriteLine("📋 About this mode:");
    Console.WriteLine("   This calls /api/OboGraph/submit-sync which executes synchronously.");
    Console.WriteLine("   The request waits for completion and returns results immediately.");
    Console.WriteLine("   Perfect for debugging - you can set breakpoints in the API.\n");

    try
    {
        using (var httpClient = new HttpClient())
        {
            string[] baseUrls = { "https://localhost:7049", "http://localhost:5000" };
            bool success = false;

            foreach (var baseUrl in baseUrls)
            {
                try
                {
                    httpClient.DefaultRequestHeaders.Accept.Clear();
                    httpClient.DefaultRequestHeaders.Accept.Add(
                        new MediaTypeWithQualityHeaderValue("application/json"));
                    httpClient.DefaultRequestHeaders.Authorization = 
                        new AuthenticationHeaderValue("Bearer", cachedBearerToken);

                    var requestPayload = new
                    {
                        SiteUrl = settings.SharePoint.SiteUrl,
                        FolderPath = settings.SharePoint.FolderPath,
                        SimulateTokenExpiration = false,
                        DelayProcessingSeconds = 0
                    };

                    var endpoint = "/api/OboGraph/submit-sync";
                    Console.WriteLine($"  Calling: {baseUrl}{endpoint}");
                    Console.WriteLine($"  Request: {System.Text.Json.JsonSerializer.Serialize(requestPayload)}\n");

                    var response = await httpClient.PostAsJsonAsync($"{baseUrl}{endpoint}", requestPayload);

                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        Console.WriteLine($"✓ Request completed successfully!");
                        Console.WriteLine($"  Status Code: {response.StatusCode}\n");
                        
                        // Parse and display the response
                        var jsonDoc = System.Text.Json.JsonDocument.Parse(content);
                        
                        if (jsonDoc.RootElement.TryGetProperty("success", out var successElement))
                        {
                            Console.WriteLine($"  Success: {successElement.GetBoolean()}");
                        }
                        
                        if (jsonDoc.RootElement.TryGetProperty("message", out var messageElement))
                        {
                            Console.WriteLine($"  Message: {messageElement.GetString()}");
                        }
                        
                        if (jsonDoc.RootElement.TryGetProperty("timestamp", out var timestampElement))
                        {
                            Console.WriteLine($"  Timestamp: {timestampElement.GetString()}");
                        }
                        
                        if (jsonDoc.RootElement.TryGetProperty("data", out var dataElement))
                        {
                            Console.WriteLine($"\n  📄 SharePoint Data:");
                            var dataJson = System.Text.Json.JsonSerializer.Serialize(
                                dataElement, 
                                new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                            Console.WriteLine($"  {dataJson.Replace("\n", "\n  ")}");
                        }
                        
                        success = true;
                        break;
                    }
                    else
                    {
                        var errorContent = await response.Content.ReadAsStringAsync();
                        Console.WriteLine($"✗ Request failed on {baseUrl}");
                        Console.WriteLine($"  Status Code: {response.StatusCode}");
                        Console.WriteLine($"  Error: {errorContent}");
                    }
                }
                catch (HttpRequestException)
                {
                    Console.WriteLine($"  Could not connect to {baseUrl}");
                    continue;
                }
            }

            if (!success)
            {
                Console.WriteLine("✗ Could not complete sync request on any URL");
                Console.WriteLine("  Make sure the OboGraphApi2 service is running");
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"✗ Unexpected Error: {ex.Message}");
    }
}

/// <summary>
/// Loads configuration from appsettings.json and appsettings.Local.json
/// </summary>
void LoadConfiguration()
{
    var builder = new ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory())
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
        .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

    configuration = builder.Build();

    // Bind to strongly-typed settings
    settings = new AppSettings();
    configuration.Bind(settings);

    // Validate required settings
    ValidateConfiguration();
}

/// <summary>
/// Validates that all required configuration values are present
/// </summary>
void ValidateConfiguration()
{
    if (string.IsNullOrEmpty(settings.AzureAd?.TenantId) || 
        settings.AzureAd.TenantId.Contains("{"))
    {
        throw new InvalidOperationException(
            "TenantId is not configured. Please update appsettings.Local.json");
    }

    if (string.IsNullOrEmpty(settings.AzureAd?.ClientId) || 
        settings.AzureAd.ClientId.Contains("{"))
    {
        throw new InvalidOperationException(
            "ClientId is not configured. Please update appsettings.Local.json");
    }

    if (settings.AzureAd?.Scopes == null || 
        settings.AzureAd.Scopes.Length == 0 ||
        settings.AzureAd.Scopes[0].Contains("{"))
    {
        throw new InvalidOperationException(
            "Scopes are not configured. Please update appsettings.Local.json");
    }

    if (string.IsNullOrEmpty(settings.Api?.BaseUrl))
    {
        throw new InvalidOperationException(
            "API BaseUrl is not configured. Please update appsettings.Local.json");
    }
}

/// <summary>
/// Displays the loaded configuration (with sensitive data masked)
/// </summary>
void DisplayConfiguration()
{
    Console.WriteLine("Configuration loaded:");
    Console.WriteLine($"  Tenant ID: {MaskValue(settings.AzureAd.TenantId)}");
    Console.WriteLine($"  Client ID: {MaskValue(settings.AzureAd.ClientId)}");
    Console.WriteLine($"  Scopes: {string.Join(", ", settings.AzureAd.Scopes)}");
    Console.WriteLine($"  API URL: {settings.Api.BaseUrl}{settings.Api.Endpoint}");
    Console.WriteLine();
}

string MaskValue(string value)
{
    if (string.IsNullOrEmpty(value) || value.Length < 8)
        return "****";
    return $"{value.Substring(0, 4)}...{value.Substring(value.Length - 4)}";
}

/// <summary>
/// Authenticates with Azure AD and retrieves a bearer token
/// </summary>
async Task<string> GetBearerTokenAsync()
{
    // Create the MSAL Public Client Application
    var app = PublicClientApplicationBuilder
        .Create(settings.AzureAd.ClientId)
        .WithAuthority(AzureCloudInstance.AzurePublic, settings.AzureAd.TenantId)
        .WithRedirectUri("http://localhost") // Required for interactive auth
        .Build();

    AuthenticationResult result;

    try
    {
        // Try to get token silently from cache first
        var accounts = await app.GetAccountsAsync();
        result = await app.AcquireTokenSilent(settings.AzureAd.Scopes, accounts.FirstOrDefault())
            .ExecuteAsync();
        
        Console.WriteLine("  Token retrieved from cache");
    }
    catch (MsalUiRequiredException)
    {
        // Token not in cache or needs refresh, acquire interactively
        Console.WriteLine("  Opening browser for interactive login...");
        result = await app.AcquireTokenInteractive(settings.AzureAd.Scopes)
            .WithPrompt(Prompt.SelectAccount)
            .ExecuteAsync();
    }

    Console.WriteLine($"  Authenticated as: {result.Account.Username}");
    Console.WriteLine($"  Token expires: {result.ExpiresOn.LocalDateTime}");

    return result.AccessToken;
}

// Strongly-typed configuration classes

/// <summary>
/// Strongly-typed configuration classes
/// </summary>
public class AppSettings
{
    public AzureAdSettings AzureAd { get; set; } = null!;
    public ApiSettings Api { get; set; } = null!;
    public SharePointSettings SharePoint { get; set; } = null!;
}

public class AzureAdSettings
{
    public string Instance { get; set; } = string.Empty;
    public string TenantId { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string[] Scopes { get; set; } = Array.Empty<string>();
}

public class ApiSettings
{
    public string BaseUrl { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
}

public class SharePointSettings
{
    public string SiteId { get; set; } = string.Empty;
    public string ListId { get; set; } = string.Empty;
    public string ItemId { get; set; } = string.Empty;
    public string SiteUrl { get; set; } = string.Empty;
    public string FolderPath { get; set; } = string.Empty;
}