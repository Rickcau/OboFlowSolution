# Testing & Validation Guide

This guide provides comprehensive testing strategies for validating the OAuth implementation and API integration.

## Unit Testing

### Console App Token Acquisition Tests

```csharp
using Microsoft.Identity.Client;
using Xunit;

namespace CopilotTokenApp.Tests
{
    public class TokenAcquisitionTests
    {
        [Fact]
        public async Task GetBearerToken_WithValidCredentials_ReturnsToken()
        {
            // Arrange
            var config = AppConfiguration.CreateDirect(
                clientId: "test-client-id",
                tenantId: "test-tenant-id",
                apiClientId: "test-api-id"
            );

            // Act & Assert - This would require mocking MSAL
            Assert.NotNull(config.ClientId);
            Assert.NotNull(config.TenantId);
        }

        [Fact]
        public void AppConfiguration_Validate_ThrowsOnMissingClientId()
        {
            // Arrange
            var config = new AppConfiguration
            {
                ClientId = null,
                TenantId = "test-tenant"
            };

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => config.Validate());
        }
    }
}
```

### API Controller Tests

```csharp
using Microsoft.AspNetCore.Mvc;
using Xunit;
using Moq;

namespace CopilotApiEndpoint.Tests
{
    public class CopilotControllerTests
    {
        [Fact]
        public async Task RetrieveFromSharePoint_WithValidToken_ReturnsOk()
        {
            // Arrange
            var mockHttpClientFactory = new Mock<IHttpClientFactory>();
            var mockConfiguration = new Mock<IConfiguration>();
            var mockLogger = new Mock<ILogger<CopilotController>>();

            var controller = new CopilotController(
                mockHttpClientFactory.Object,
                mockConfiguration.Object,
                mockLogger.Object
            );

            var request = new SharePointRetrievalRequest
            {
                SiteId = "test-site",
                ListId = "test-list",
                ItemId = "test-item"
            };

            // Act - This would require proper mocking of HttpContext
            // var result = await controller.RetrieveFromSharePoint(request);

            // Assert
            // Assert.IsType<OkObjectResult>(result);
        }
    }
}
```

## Integration Testing

### End-to-End Flow Test

Create a test that validates the complete flow:

```csharp
using System.Net.Http;
using Xunit;

namespace CopilotTokenApp.IntegrationTests
{
    public class EndToEndFlowTests : IClassFixture<ApiWebApplicationFactory>
    {
        private readonly HttpClient _apiClient;

        public EndToEndFlowTests(ApiWebApplicationFactory factory)
        {
            _apiClient = factory.CreateClient();
        }

        [Fact]
        public async Task CompleteFlow_Authentication_ApiCall_GraphCall_Success()
        {
            // Step 1: Get token (requires manual authentication in test)
            // In real tests, use a test user with known credentials
            
            // Step 2: Call API with token
            _apiClient.DefaultRequestHeaders.Authorization = 
                new AuthenticationHeaderValue("Bearer", "test-token");

            var request = new SharePointRetrievalRequest
            {
                SiteId = "test-site-id",
                ListId = "test-list-id",
                ItemId = "1"
            };

            // Step 3: Verify response
            var response = await _apiClient.PostAsJsonAsync(
                "/api/copilot/retrieve", 
                request
            );

            Assert.True(response.IsSuccessStatusCode);
        }
    }
}
```

## Manual Testing Scenarios

### Scenario 1: First-Time Authentication

**Test Steps:**
1. Clear token cache: Delete `~/.IdentityService` or `%LOCALAPPDATA%\.IdentityService`
2. Run console app
3. Browser should open automatically
4. Complete authentication
5. Verify token is acquired and API call succeeds

**Expected Results:**
- ✅ Browser opens to Azure AD login page
- ✅ User can enter credentials
- ✅ Token is acquired successfully
- ✅ API call returns 200 OK
- ✅ Console displays success message

**Validation:**
```bash
# Check token cache was created
ls ~/.IdentityService  # Linux/Mac
dir %LOCALAPPDATA%\.IdentityService  # Windows
```

### Scenario 2: Cached Token Usage

**Test Steps:**
1. Run console app second time (without clearing cache)
2. Should NOT open browser
3. Should use cached token

**Expected Results:**
- ✅ No browser interaction
- ✅ Token retrieved from cache
- ✅ API call succeeds
- ✅ Faster execution time

### Scenario 3: Expired Token Refresh

**Test Steps:**
1. Modify token expiration manually (for testing)
2. Run console app
3. Should refresh token automatically

**Expected Results:**
- ✅ Detects expired token
- ✅ Uses refresh token to get new access token
- ✅ No user interaction required
- ✅ API call succeeds

### Scenario 4: Invalid Token Handling

**Test Steps:**
1. Modify token in memory (inject invalid token)
2. Make API call
3. Verify error handling

**Expected Results:**
- ✅ API returns 401 Unauthorized
- ✅ Console app displays appropriate error message
- ✅ Offers to re-authenticate

### Scenario 5: API Permission Validation

**Test Steps:**
1. Remove Graph API permissions from API app registration
2. Run the flow
3. Verify error handling

**Expected Results:**
- ✅ OBO flow fails with permission error
- ✅ API returns 403 Forbidden
- ✅ Error message indicates permission issue

## Token Validation Tests

### Validate Token Structure

```bash
# Decode JWT token (without verification)
# Visit: https://jwt.io

# Check token claims
{
  "aud": "api://your-api-client-id",  # Should match your API
  "iss": "https://login.microsoftonline.com/{tenant}/v2.0",
  "exp": 1635728400,  # Should be in future
  "scp": "access_as_user"  # Should contain required scope
}
```

### Test Token Expiration

```powershell
# PowerShell script to check token expiration
$token = "your-jwt-token-here"
$tokenParts = $token.Split('.')
$payload = [System.Text.Encoding]::UTF8.GetString(
    [System.Convert]::FromBase64String($tokenParts[1])
)
$json = $payload | ConvertFrom-Json
$expiry = [DateTimeOffset]::FromUnixTimeSeconds($json.exp)
Write-Host "Token expires: $($expiry.LocalDateTime)"
```

## API Testing with Tools

### Using Postman

**Collection Setup:**

1. **Get Token** (Manual step - copy from console app output)

2. **Test API Endpoint:**
```
POST https://localhost:5001/api/copilot/retrieve
Headers:
  Authorization: Bearer {{token}}
  Content-Type: application/json
Body:
{
  "siteId": "your-site-id",
  "listId": "your-list-id",
  "itemId": "1"
}
```

### Using cURL

```bash
# Store token in variable
TOKEN="your-bearer-token-here"

# Test API call
curl -X POST https://localhost:5001/api/copilot/retrieve \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "siteId": "test-site",
    "listId": "test-list",
    "itemId": "1"
  }'
```

### Using PowerShell

```powershell
# Get token from console app
$token = "your-bearer-token-here"

# Prepare request
$headers = @{
    "Authorization" = "Bearer $token"
    "Content-Type" = "application/json"
}

$body = @{
    siteId = "test-site"
    listId = "test-list"
    itemId = "1"
} | ConvertTo-Json

# Make request
$response = Invoke-RestMethod `
    -Uri "https://localhost:5001/api/copilot/retrieve" `
    -Method Post `
    -Headers $headers `
    -Body $body

# Display response
$response | ConvertTo-Json -Depth 10
```

## Performance Testing

### Load Testing with k6

```javascript
import http from 'k6/http';
import { check, sleep } from 'k6';

export let options = {
    stages: [
        { duration: '30s', target: 10 },  // Ramp up to 10 users
        { duration: '1m', target: 10 },   // Stay at 10 users
        { duration: '30s', target: 0 },   // Ramp down to 0 users
    ],
};

export default function () {
    const token = __ENV.BEARER_TOKEN;
    const payload = JSON.stringify({
        siteId: 'test-site',
        listId: 'test-list',
        itemId: '1',
    });

    const params = {
        headers: {
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${token}`,
        },
    };

    let response = http.post(
        'https://localhost:5001/api/copilot/retrieve',
        payload,
        params
    );

    check(response, {
        'status is 200': (r) => r.status === 200,
        'response time < 500ms': (r) => r.timings.duration < 500,
    });

    sleep(1);
}
```

Run with:
```bash
k6 run --env BEARER_TOKEN="your-token" load-test.js
```

## Security Testing

### Test Cases

#### 1. Missing Token
```bash
curl -X POST https://localhost:5001/api/copilot/retrieve \
  -H "Content-Type: application/json" \
  -d '{"siteId":"test"}'
```
**Expected**: 401 Unauthorized

#### 2. Malformed Token
```bash
curl -X POST https://localhost:5001/api/copilot/retrieve \
  -H "Authorization: Bearer invalid-token" \
  -H "Content-Type: application/json" \
  -d '{"siteId":"test"}'
```
**Expected**: 401 Unauthorized

#### 3. Expired Token
```bash
# Use a token that's already expired
curl -X POST https://localhost:5001/api/copilot/retrieve \
  -H "Authorization: Bearer expired-token" \
  -H "Content-Type: application/json" \
  -d '{"siteId":"test"}'
```
**Expected**: 401 Unauthorized with expiration message

#### 4. Wrong Audience
```bash
# Use a token issued for a different API
curl -X POST https://localhost:5001/api/copilot/retrieve \
  -H "Authorization: Bearer wrong-audience-token" \
  -H "Content-Type: application/json" \
  -d '{"siteId":"test"}'
```
**Expected**: 401 Unauthorized

## Monitoring & Logging Validation

### Check Console App Logs

Look for these log entries:
```
✓ Successfully obtained bearer token
  Token (first 20 chars): eyJ0eXAiOiJKV1QiLCJ...
✓ API call successful!
  Status Code: OK
```

### Check API Logs

Look for these log entries:
```
info: Starting SharePoint retrieval via Copilot API
info: Received bearer token (first 20 chars): eyJ0...
info: Successfully obtained token for Copilot API
info: Calling Graph API: https://graph.microsoft.com/v1.0/...
info: Successfully retrieved item from SharePoint
```

### Application Insights Queries

If using Application Insights:

```kusto
// Failed authentication attempts
requests
| where resultCode == "401"
| summarize count() by bin(timestamp, 1h)

// Average response time
requests
| where success == true
| summarize avg(duration) by bin(timestamp, 5m)

// Token acquisition duration
dependencies
| where target == "login.microsoftonline.com"
| summarize avg(duration) by bin(timestamp, 5m)
```

## Checklist: Production Readiness

Before deploying to production, verify:

- [ ] All secrets stored in Azure Key Vault
- [ ] HTTPS enforced on all endpoints
- [ ] Token validation fully implemented
- [ ] Error handling covers all scenarios
- [ ] Logging configured and tested
- [ ] Load testing completed successfully
- [ ] Security testing passed
- [ ] Health check endpoints implemented
- [ ] Monitoring and alerts configured
- [ ] Documentation updated
- [ ] Deployment runbook created
- [ ] Rollback plan documented
- [ ] Rate limiting implemented
- [ ] CORS configured correctly (if needed)
- [ ] API versioning strategy defined

## Common Issues & Solutions

| Issue | Symptom | Solution |
|-------|---------|----------|
| Token cache permission denied | "Access denied" on token cache | Run with elevated permissions or check folder permissions |
| Browser doesn't open | No browser window appears | Copy URL from console and paste in browser |
| HTTPS certificate error | SSL/TLS error | Trust development certificate: `dotnet dev-certs https --trust` |
| Graph API 403 | Permission denied | Verify admin consent was granted |
| OBO flow fails | "invalid_grant" error | Check client secret hasn't expired |
| Port already in use | "Address already in use" | Change port in launchSettings.json |

## Automated Testing Pipeline

### GitHub Actions Example

```yaml
name: Build and Test

on: [push, pull_request]

jobs:
  test:
    runs-on: ubuntu-latest
    
    steps:
    - uses: actions/checkout@v2
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v1
      with:
        dotnet-version: '8.0.x'
    
    - name: Restore dependencies
      run: dotnet restore
    
    - name: Build
      run: dotnet build --no-restore
    
    - name: Test
      run: dotnet test --no-build --verbosity normal
    
    - name: Security scan
      run: dotnet tool install --global security-scan
      # Add security scanning
```

## Test Data Management

### Sample Test Data

```json
{
  "testUsers": [
    {
      "username": "testuser1@contoso.com",
      "role": "admin",
      "permissions": ["read", "write"]
    }
  ],
  "testSites": [
    {
      "siteId": "contoso.sharepoint.com,12345",
      "listId": "abcd-1234",
      "items": ["1", "2", "3"]
    }
  ]
}
```

## Next Steps

1. Implement automated testing
2. Set up CI/CD pipeline
3. Configure monitoring and alerts
4. Perform security audit
5. Load test with production-like data
6. Create disaster recovery plan
