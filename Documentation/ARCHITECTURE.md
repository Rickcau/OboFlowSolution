# OAuth Flow & Token Management Architecture

## Overview

This document provides a detailed explanation of the OAuth 2.0 flows, token management, and API integration patterns used in this solution.

## Authentication Flows

### 1. Authorization Code Flow with PKCE (Console App)

The console application uses the **OAuth 2.0 Authorization Code Flow** with **PKCE (Proof Key for Code Exchange)** for secure user authentication.

**What is PKCE?**
PKCE is a security extension to OAuth 2.0 that prevents authorization code interception attacks. It works by:
1. **Code Challenge**: The app generates a random "code verifier" and creates a "code challenge" from it before starting authentication
2. **Challenge Sent**: The code challenge is sent with the authorization request
3. **Code Returned**: Azure AD returns an authorization code
4. **Verifier Sent**: The app sends the original code verifier when exchanging the code for tokens
5. **Verification**: Azure AD verifies that the code verifier matches the original challenge

This ensures that even if an attacker intercepts the authorization code, they cannot exchange it for tokens without the original code verifier.

**Why PKCE for Console Apps?**
- Console apps are "public clients" that cannot securely store client secrets
- PKCE provides security without requiring a client secret
- Protects against authorization code interception on the redirect URI

```
┌─────────┐                                         ┌──────────────┐
│ Console │                                         │   Azure AD   │
│   App   │                                         │              │
└────┬────┘                                         └──────┬───────┘
     │                                                     │
     │ 1. Request authorization (with PKCE)                │
     │────────────────────────────────────────────────────>│
     │                                                     │
     │ 2. Redirect to login page                           │
     │<────────────────────────────────────────────────────│
     │                                                     │
     │ [User authenticates in browser]                     │
     │                                                     │
     │ 3. Authorization code (to redirect URI)             │
     │<────────────────────────────────────────────────────│
     │                                                     │
     │ 4. Exchange code for tokens (with PKCE verifier)    │
     │────────────────────────────────────────────────────>│
     │                                                     │
     │ 5. Access token + Refresh token                     │
     │<────────────────────────────────────────────────────│
     │                                                     │
```

**Key Components:**
- **Code Challenge**: Generated before authentication
- **Code Verifier**: Used when exchanging code for token
- **Prevents token interception attacks**

### 2. On-Behalf-Of (OBO) Flow (API to Graph)

The API uses the **OAuth 2.0 On-Behalf-Of Flow** to maintain user context while accessing downstream APIs.

```
┌─────────┐         ┌─────────┐         ┌──────────┐         ┌────────────┐
│ Console │         │   API   │         │ Azure AD │         │   Graph    │
│   App   │         │         │         │          │         │    API     │
└────┬────┘         └────┬────┘         └─────┬────┘         └─────┬──────┘
     │                   │                    │                    │
     │ Bearer Token      │                    │                    │
     │ (User context)    │                    │                    │
     │──────────────────>│                    │                    │
     │                   │                    │                    │
     │                   │ OBO Token Request  │                    │
     │                   │ (User token +      │                    │
     │                   │  Client secret)    │                    │
     │                   │───────────────────>│                    │
     │                   │                    │                    │
     │                   │ New Access Token   │                    │
     │                   │ (Graph scope)      │                    │
     │                   │<───────────────────│                    │
     │                   │                    │                    │
     │                   │ Graph API Request  │                    │
     │                   │ (with new token)   │                    │
     │                   │────────────────────────────────────────>│
     │                   │                    │                    │
     │                   │           SharePoint Data               │
     │                   │<────────────────────────────────────────│
     │                   │                    │                    │
     │   API Response    │                    │                    │
     │<──────────────────│                    │                    │
     │                   │                    │                    │
```

**Key Points:**
- Maintains original user's identity and permissions
- API acts on behalf of the user
- Requires confidential client credentials

## Token Types and Lifecycle

### Access Token

**Purpose**: Bearer token for API authentication

**Structure** (JWT):
```json
{
  "header": {
    "typ": "JWT",
    "alg": "RS256",
    "kid": "key-identifier"
  },
  "payload": {
    "aud": "api://your-api-client-id",
    "iss": "https://login.microsoftonline.com/{tenant}/v2.0",
    "iat": 1635724800,
    "exp": 1635728400,
    "sub": "user-object-id",
    "name": "John Doe",
    "scp": "access_as_user"
  },
  "signature": "..."
}
```

**Lifecycle**:
- **Issued**: After successful authentication
- **Lifetime**: Typically 1 hour
- **Storage**: In-memory (MSAL cache)
- **Renewal**: Automatic via refresh token

### Refresh Token

**Purpose**: Long-lived token to obtain new access tokens

**Characteristics**:
- **Lifetime**: Days to months (configurable)
- **Storage**: Encrypted in MSAL token cache
- **Usage**: Automatic by MSAL library
- **Rotation**: Optional (recommended for security)

### ID Token

**Purpose**: Contains user identity information

**Not used in this solution** but available if needed for user profile data.

## Security Considerations

### Token Storage

```
Console App (Public Client):
├── Token Cache Location: 
│   ├── Windows: %LOCALAPPDATA%\.IdentityService
│   ├── macOS: ~/.IdentityService
│   └── Linux: ~/.IdentityService
├── Encryption: DPAPI (Windows) / Keychain (macOS) / encrypted file (Linux)
└── Scope: User-specific

API (Confidential Client):
├── Secrets: Azure Key Vault (production)
├── Environment Variables: Development only
└── Never in source code
```

### Token Validation (API)

The API validates incoming tokens using these checks:

1. **Signature Verification**: Uses Azure AD public keys
2. **Issuer Validation**: Ensures token from correct Azure AD tenant
3. **Audience Validation**: Confirms token intended for this API
4. **Expiration Check**: Rejects expired tokens
5. **Scope Validation**: Verifies required permissions

### Best Practices Implemented

✅ **PKCE (Proof Key for Code Exchange) for public clients** - Prevents authorization code interception
✅ **Token caching** - Reduces authentication requests
✅ **Automatic refresh** - Seamless token renewal
✅ **HTTPS only** - All communications encrypted
✅ **Minimal scope** - Least privilege principle
✅ **Token validation** - Comprehensive JWT checks
✅ **Error handling** - Graceful failure recovery

## API Flow Details

### Complete Request-Response Cycle

```
1. Console App Startup
   └─> MSAL.NET initialization
       └─> Check token cache
           ├─> Found: Use cached token
           └─> Not found: Interactive login
               └─> Browser authentication
                   └─> Token received & cached

2. API Request Preparation
   └─> Create HttpClient
       └─> Add Authorization header
           └─> Format: "Bearer {token}"
               └─> Serialize request payload
                   └─> Send POST request

3. API Receives Request
   └─> JWT middleware intercepts
       └─> Validate token
           ├─> Invalid: Return 401 Unauthorized
           └─> Valid: Continue to controller
               └─> Extract user claims
                   └─> Process request

4. OBO Token Exchange
   └─> Extract user token from request
       └─> Call Azure AD with:
           ├─> User's access token
           ├─> Client ID + Secret
           └─> Target scope (Graph API)
               └─> Receive Graph token

5. Call Microsoft Graph
   └─> Create authenticated request
       └─> Authorization: Bearer {graph_token}
           └─> GET/POST to Graph endpoint
               └─> Receive SharePoint data

6. Return Response
   └─> Format response
       └─> Return to console app
           └─> Display results
```

## Error Handling Strategy

### Console App Error Scenarios

| Error | Cause | Recovery |
|-------|-------|----------|
| `MsalUiRequiredException` | Token expired/not in cache | Trigger interactive login |
| `MsalServiceException` | Azure AD service issue | Retry with backoff |
| `HttpRequestException` | API unreachable | Check network/URL |
| `401 Unauthorized` | Invalid/expired token | Re-authenticate |

### API Error Scenarios

| Error | Cause | Response |
|-------|-------|----------|
| Token validation failure | Invalid token | 401 with details |
| OBO flow failure | Insufficient permissions | 403 with details |
| Graph API failure | Permission/network issue | 500 with details |
| Rate limiting | Too many requests | 429 with retry-after |

## Performance Optimization

### Token Caching Strategy

```csharp
// MSAL automatically implements this pattern:
1. Request token
   ├─> Check in-memory cache
   │   └─> Found & valid: Return immediately (0ms)
   ├─> Check persistent cache
   │   └─> Found & valid: Return (50-100ms)
   └─> Expired or not found
       └─> Use refresh token (200-500ms)
           └─> Failed: Interactive login (2-10s)
```

### Connection Pooling

```csharp
// HttpClient reuse pattern
services.AddHttpClient(); // Singleton, connection pooling enabled
```

### Recommended Improvements

1. **Implement circuit breaker** for downstream API calls
2. **Add response caching** for frequently accessed data
3. **Use async/await consistently** for I/O operations
4. **Implement request batching** for multiple Graph calls
5. **Add telemetry** for performance monitoring

## Scalability Considerations

### Horizontal Scaling (API)

```
Load Balancer
      │
      ├─> API Instance 1
      ├─> API Instance 2
      └─> API Instance 3
          │
          └─> Shared Token Cache (Redis/Cosmos DB)
              └─> Azure Key Vault (Secrets)
```

### Token Cache for Multi-Instance

```csharp
// For distributed scenarios, implement distributed cache
services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = "your-redis-connection";
});
```

## Monitoring & Observability

### Key Metrics to Track

1. **Authentication**
   - Login success rate
   - Token refresh rate
   - Authentication duration

2. **API Performance**
   - Request latency
   - Error rate (by status code)
   - Concurrent requests

3. **Token Management**
   - Token cache hit rate
   - Token expiration events
   - OBO flow duration

### Recommended Tools

- **Application Insights**: End-to-end telemetry
- **Azure Monitor**: Infrastructure monitoring
- **Log Analytics**: Centralized logging

## Additional Resources

### Microsoft Documentation
- [OAuth 2.0 and OpenID Connect](https://docs.microsoft.com/azure/active-directory/develop/v2-protocols)
- [MSAL.NET](https://docs.microsoft.com/azure/active-directory/develop/msal-overview)
- [Microsoft Graph](https://docs.microsoft.com/graph/overview)

### Security Resources
- [OWASP OAuth 2.0 Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/OAuth2_Cheat_Sheet.html)
- [Azure AD Security Best Practices](https://docs.microsoft.com/azure/active-directory/develop/identity-platform-integration-checklist)
