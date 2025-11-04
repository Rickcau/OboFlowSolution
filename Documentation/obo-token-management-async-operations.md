# Token Management for Delayed Operations in OBO Flow

## Scenario

**App1** (front-end or API gateway) authenticates users and makes requests to **App2** (backend service). App2 needs to call Microsoft Graph API on behalf of the authenticated user using the On-Behalf-Of (OBO) flow.

**The Challenge:** App2 encounters a rate limit (HTTP 429) from Graph API. After multiple retries fail, App2 needs to schedule the operation for later execution. This raises the question: *How does App2 authenticate as that user when the retry executes minutes or hours later?*

---

## Communication Flow Diagram

```mermaid
sequenceDiagram
    participant User
    participant App1
    participant App2
    participant GraphAPI
    participant Queue

    Note over User,App1: Initial Request
    User->>App1: Request with authentication
    App1->>App1: Validate user session
    App1->>App2: Call API with user token
    
    Note over App2,GraphAPI: Immediate Execution Attempt
    App2->>GraphAPI: Exchange token (OBO flow)
    GraphAPI->>App2: Return OBO access token
    App2->>GraphAPI: Call Graph API
    GraphAPI->>App2: 429 Rate Limit Error
    
    Note over App2: Retry attempts (5x)
    loop Retry 5 times
        App2->>GraphAPI: Retry call
        GraphAPI->>App2: 429 Rate Limit Error
    end
    
    Note over App2,Queue: Schedule for Later
    App2->>Queue: Enqueue {userId, operation, details}
    App2->>App1: Return "scheduled for retry" response
    App1->>User: "Request queued, will retry"
    
    Note over Queue,App1: Later Execution (minutes/hours later)
    Queue->>App2: Time to retry operation
    App2->>App1: Request fresh token for userId
    App1->>App1: Check user session validity
    App1->>App2: Return fresh user token
    App2->>GraphAPI: Exchange token (OBO flow)
    GraphAPI->>App2: Return new OBO access token
    App2->>GraphAPI: Execute Graph API call
    GraphAPI->>App2: Success (200 OK)
    App2->>Queue: Mark job complete
```

---

## Why Store User Context Instead of Caching Tokens

### ❌ **Problems with Caching OBO Access Tokens**

| Issue | Description |
|-------|-------------|
| **Short Lifespan** | Access tokens typically expire in 1 hour. Your retry might happen hours or days later. |
| **Security Risk** | Storing access tokens increases attack surface. If App2's storage is compromised, attackers get direct access to Graph API. |
| **No Refresh Capability** | OBO access tokens don't come with refresh tokens, so you can't renew them when they expire. |
| **Stale Permissions** | User permissions might change between initial request and retry. Cached token won't reflect these changes. |
| **Session Invalidation** | If user logs out or session is revoked, cached token should not work, but might still be valid. |

### ✅ **Benefits of Storing User Context + Requesting Fresh Tokens**

#### **1. Security & Compliance**
```
Stored Data (safe):
{
  "userId": "user@company.com",
  "operation": "update_calendar",
  "requestDetails": {...},
  "enqueuedAt": "2025-11-03T10:00:00Z"
}
```
- No sensitive credentials stored
- Breach of App2's queue storage reveals *what* needs doing, not *how* to authenticate
- Maintains principle of least privilege

#### **2. Respects User Session Lifecycle**
When retry executes:
- App1 validates the user session is still active
- If user logged out → operation fails gracefully
- If user permissions changed → new token reflects current state
- If conditional access policies changed (MFA, location) → properly enforced

#### **3. Token Freshness**
```
Time 0:    User authenticated, token issued (expires at Time +1hr)
Time +5m:  429 error, operation queued
Time +3hr: Retry executes
           ❌ Cached token expired at Time +1hr
           ✅ Request fresh token from App1 → works
```

#### **4. Simplified Architecture**
- App2 doesn't need secure token storage infrastructure
- No token refresh logic in App2
- Clear separation of concerns: App1 manages auth, App2 manages operations

#### **5. Audit Trail**
Every retry operation:
- Validates current user authorization through App1
- Logs token issuance in App1
- Creates clear audit trail of "User X authorized operation Y at retry time"

---

## Implementation Pattern

### **What to Store in Queue**
```json
{
  "jobId": "abc-123",
  "userId": "user@company.com",
  "operation": "graph_api_call",
  "endpoint": "/me/calendar/events",
  "payload": {...},
  "enqueuedAt": "2025-11-03T10:00:00Z",
  "retryCount": 0,
  "maxRetries": 3
}
```

### **Retry Execution Flow**
```csharp
// Retry worker in App2
public async Task<ExecutionResult> ExecuteRetryAsync(QueuedJob job)
{
    // 1. Request fresh token from App1
    var tokenResponse = await _app1Client.GetTokenForUserAsync(job.UserId);
    
    if (tokenResponse.Status == SessionStatus.Invalid)
    {
        _logger.LogWarning("User session expired for job {JobId}, cancelling", job.JobId);
        await job.MarkFailedAsync("User session no longer valid");
        return ExecutionResult.SessionExpired;
    }
    
    // 2. Use OBO flow with fresh token
    var userToken = tokenResponse.Token;
    var oboToken = await ExchangeForOboTokenAsync(userToken);
    
    // 3. Execute operation
    var result = await _graphApiClient.CallAsync(
        oboToken, 
        job.Endpoint, 
        job.Payload
    );
    
    if (result.IsSuccess)
    {
        await job.MarkCompleteAsync();
        return ExecutionResult.Success;
    }
    else if (result.StatusCode == HttpStatusCode.TooManyRequests)
    {
        // Still rate limited, re-queue with exponential backoff
        await job.RetryWithBackoffAsync();
        return ExecutionResult.RateLimited;
    }
    
    return ExecutionResult.Failed;
}

// Helper method for OBO token exchange
private async Task<string> ExchangeForOboTokenAsync(string userToken)
{
    var confidentialClient = ConfidentialClientApplicationBuilder
        .Create(_clientId)
        .WithClientSecret(_clientSecret)
        .WithAuthority(new Uri(_authority))
        .Build();
    
    var userAssertion = new UserAssertion(userToken);
    var scopes = new[] { "https://graph.microsoft.com/.default" };
    
    var result = await confidentialClient
        .AcquireTokenOnBehalfOf(scopes, userAssertion)
        .ExecuteAsync();
    
    return result.AccessToken;
}
```

---

## Summary

**Store user context, not tokens.** When retry time comes:
1. App2 asks App1 for a fresh token
2. App1 validates the user session is still valid
3. App1 issues a new token
4. App2 proceeds with OBO flow using fresh token

This approach maintains security, respects user session lifecycles, and creates proper audit trails—all while solving the token expiration problem elegantly.