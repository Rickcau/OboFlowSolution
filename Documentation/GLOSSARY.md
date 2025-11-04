# Glossary - OAuth & Identity Terms

This document defines all acronyms, technical terms, and concepts used throughout the solution.

## Acronyms

### PKCE
**Proof Key for Code Exchange**

A security extension to OAuth 2.0 that protects against authorization code interception attacks. 

**How it works:**
1. App generates a random "code verifier" (a cryptographically random string)
2. App creates a "code challenge" by hashing the verifier
3. Code challenge is sent with the authorization request
4. Azure AD returns an authorization code
5. App sends the original code verifier when exchanging the code for tokens
6. Azure AD verifies the verifier matches the original challenge

**Why it matters:**
- Protects public clients (like console apps) that can't store secrets
- Prevents attackers from using intercepted authorization codes
- Required for mobile and desktop applications

**Pronounced:** "Pixie" (commonly) or spelled out "P-K-C-E"

---

### OBO
**On-Behalf-Of (Flow)**

An OAuth 2.0 flow where a service (middle-tier API) exchanges a user's token for a new token to call a downstream API while maintaining the user's identity.

**Example:** 
- User authenticates to Console App
- Console App calls your API with user's token
- Your API uses OBO to get a Graph API token
- Your API calls Graph as that user (not as itself)

**Key characteristic:** User identity is maintained throughout the chain.

---

### JWT
**JSON Web Token**

A compact, URL-safe token format that contains claims (statements about the user). Used for authentication and authorization.

**Structure:**
```
header.payload.signature

Example:
eyJhbGciOiJSUzI1NiIs...  ← Header (algorithm, type)
eyJzdWIiOiIxMjM0NTY3...  ← Payload (claims about user)
TJVA95OrM7E2cBab30R...  ← Signature (verification)
```

**Common Claims:**
- `aud` (audience): Who the token is for
- `iss` (issuer): Who created the token
- `exp` (expiration): When it expires
- `sub` (subject): Who the token is about
- `scp` (scopes): What permissions are granted

---

### MSAL
**Microsoft Authentication Library**

Microsoft's library for implementing OAuth 2.0 and OpenID Connect authentication with Azure AD.

**Versions:**
- **MSAL.NET** - For .NET applications (used in this solution)
- **MSAL.js** - For JavaScript applications
- **MSAL Python** - For Python applications
- **MSAL Java** - For Java applications

**Key features:**
- Token acquisition and caching
- Automatic token refresh
- Supports multiple auth flows
- Cross-platform support

---

### API
**Application Programming Interface**

A set of rules and protocols for building and interacting with software applications. In this solution, refers to the ASP.NET API that receives tokens and calls Microsoft Graph.

---

### SPA
**Single Page Application**

A web application that loads a single HTML page and dynamically updates content. Relevant because SPAs use similar OAuth flows to console apps (public clients with PKCE).

---

### CORS
**Cross-Origin Resource Sharing**

A security feature that controls which domains can call your API from a browser. Important for web applications calling your API.

---

### TLS
**Transport Layer Security**

The protocol that provides encryption for HTTPS connections. Ensures data sent between client and server is encrypted.

---

### HTTPS
**HyperText Transfer Protocol Secure**

HTTP over TLS/SSL. All OAuth communications must use HTTPS to prevent token interception.

---

### AAD
**Azure Active Directory**

Microsoft's cloud-based identity and access management service (now also called "Microsoft Entra ID").

---

### RBAC
**Role-Based Access Control**

Security model that restricts access based on user roles. Users are assigned roles, and roles have permissions.

---

### SSO
**Single Sign-On**

Authentication scheme that allows users to log in once and access multiple applications without re-authenticating.

---

## OAuth 2.0 Terms

### Access Token
A credential used to access protected resources. Short-lived (typically 1 hour). Contains information about the user and their permissions.

### Refresh Token
A long-lived credential used to obtain new access tokens without requiring the user to re-authenticate. Can last days, weeks, or months.

### Authorization Code
A temporary code returned by the authorization server that can be exchanged for tokens. Short-lived (typically 10 minutes).

### Scope
A permission that defines what an application can do. Examples:
- `User.Read` - Read user profile
- `Sites.Read.All` - Read SharePoint sites
- `Files.ReadWrite` - Read and write files

### Redirect URI
The URL where the authorization server sends the user after authentication. Must be registered in Azure AD.

### Client ID
A unique identifier for your application registered in Azure AD. Public (not secret).

### Client Secret
A password for your application. Used by confidential clients (APIs, server apps). Must be kept secret.

### Tenant
An instance of Azure AD representing an organization. Identified by:
- Tenant ID (GUID)
- Tenant name (e.g., `contoso.onmicrosoft.com`)

### Grant Type
The OAuth flow being used. Examples:
- `authorization_code` - Authorization Code Flow
- `urn:ietf:params:oauth:grant-type:jwt-bearer` - On-Behalf-Of Flow
- `client_credentials` - Client Credentials Flow

## Authentication vs Authorization

### Authentication
**"Who are you?"**

The process of verifying identity. In this solution:
- User logs in with username/password (+ MFA)
- Azure AD verifies identity
- User receives tokens proving who they are

### Authorization
**"What can you do?"**

The process of verifying permissions. In this solution:
- API validates the token
- Checks scopes/permissions
- Allows or denies access to resources

## Client Types

### Public Client
An application that **cannot** keep secrets securely.

**Examples:**
- Console applications (this solution)
- Mobile apps
- Desktop applications
- Single Page Applications (SPAs)

**Security:**
- Uses PKCE instead of client secrets
- Cannot use client credentials flow

### Confidential Client
An application that **can** keep secrets securely.

**Examples:**
- Web APIs (this solution's API)
- Web applications with server backend
- Daemon/background services

**Security:**
- Uses client secrets or certificates
- Can use client credentials flow

## Token Types in This Solution

### User Token (Console App)
- **Audience:** Your API (`api://your-api-client-id`)
- **Purpose:** Authenticate to your API
- **Scopes:** `access_as_user` (or custom scope)
- **Type:** Delegated permissions

### Graph Token (API via OBO)
- **Audience:** Microsoft Graph (`https://graph.microsoft.com`)
- **Purpose:** Call Microsoft Graph/SharePoint
- **Scopes:** `Sites.Read.All`, `Files.Read.All`, etc.
- **Type:** Delegated permissions (maintains user context)

## Common Flows Comparison

### Authorization Code Flow (Console App)
```
User → Azure AD → Console App
- User authenticates
- Receives token for API
- Public client (PKCE)
```

### On-Behalf-Of Flow (API)
```
Console App → API → Azure AD → Graph API
- API receives user token
- Exchanges for Graph token
- Maintains user identity
```

### Client Credentials Flow (Not Used)
```
API → Azure AD → Graph API
- API authenticates as itself
- No user context
- Application permissions
```

## Security Concepts

### Defense in Depth
Multiple layers of security controls. In this solution:
1. Transport security (HTTPS/TLS)
2. Authentication (Azure AD)
3. Authorization (scopes/permissions)
4. Token validation (signature, expiration, audience)
5. Input validation
6. Secrets management

### Least Privilege
Granting only the minimum permissions needed. Examples:
- `Sites.Read.All` instead of `Sites.FullControl.All`
- Delegated permissions instead of Application permissions
- Short token lifetimes

### Token Lifetime
How long a token is valid:
- **Access Token:** ~1 hour (configurable)
- **Refresh Token:** Days to months (configurable)
- **Authorization Code:** ~10 minutes

### Token Caching
Storing tokens to avoid repeated authentication:
- **Where:** Local encrypted storage (`~/.IdentityService`)
- **Encryption:** DPAPI (Windows) / Keychain (Mac) / encrypted file (Linux)
- **Benefits:** Better performance, reduced auth requests

## Graph API Terms

### Microsoft Graph
A unified API endpoint for accessing Microsoft 365 data:
- SharePoint
- OneDrive
- Outlook
- Teams
- User profiles

**Base URL:** `https://graph.microsoft.com/v1.0/`

### SharePoint Site
A collaboration site in SharePoint. Identified by:
- Site ID
- Site URL

### List
A SharePoint list containing items. Like a database table.

### Item
A single entry in a SharePoint list. Like a database row.

## Development Terms

### Middleware
Software that sits between the request and response in ASP.NET:
- `UseAuthentication()` - Validates tokens
- `UseAuthorization()` - Checks permissions

### Dependency Injection
Design pattern where dependencies are provided to a class rather than created by it. Used throughout ASP.NET Core.

### Environment Variables
Configuration values stored outside the application:
- `AZURE_CLIENT_ID`
- `AZURE_TENANT_ID`
- More secure than hardcoding

## Common Errors

### AADSTS Error Codes
Azure AD error codes (all start with "AADSTS"):

- **AADSTS50058** - Silent authentication failed (token expired)
- **AADSTS65001** - User hasn't consented to permissions
- **AADSTS700016** - Application not found (wrong Client ID)
- **AADSTS70011** - Invalid scope format

### HTTP Status Codes
- **200 OK** - Success
- **401 Unauthorized** - Missing or invalid token
- **403 Forbidden** - Valid token but insufficient permissions
- **429 Too Many Requests** - Rate limited

## Related Resources

### Official Microsoft Documentation
- [OAuth 2.0 RFC](https://tools.ietf.org/html/rfc6749)
- [PKCE RFC](https://tools.ietf.org/html/rfc7636)
- [JWT RFC](https://tools.ietf.org/html/rfc7519)
- [Microsoft Identity Platform](https://docs.microsoft.com/azure/active-directory/develop/)

### Tools
- [JWT.io](https://jwt.io) - Decode and inspect JWTs
- [OAuth.net](https://oauth.net) - OAuth 2.0 resources
- [Postman](https://www.postman.com) - API testing

---

## Quick Reference

| Term | Full Name | Used For |
|------|-----------|----------|
| PKCE | Proof Key for Code Exchange | Securing public clients |
| OBO | On-Behalf-Of | Maintaining user context through API chains |
| JWT | JSON Web Token | Access tokens format |
| MSAL | Microsoft Authentication Library | Implementing OAuth in code |
| AAD | Azure Active Directory | Identity provider |
| RBAC | Role-Based Access Control | Permission management |
| CORS | Cross-Origin Resource Sharing | Web API security |
| TLS | Transport Layer Security | HTTPS encryption |

---

*This glossary is part of the Azure AD OAuth & Copilot Retrieval API solution documentation.*
