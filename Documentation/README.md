# Azure AD OAuth & Bearer Token Management with Copilot Retrieval API

This solution demonstrates how to build a .NET console application that authenticates with Azure AD, retrieves a bearer token, and calls an ASP.NET API that uses the token to access the Microsoft 365 Copilot Retrieval API for SharePoint.

## Architecture Overview

```
┌─────────────────────┐
│  Console App        │
│  (User Auth)        │
└──────────┬──────────┘
           │ 1. Interactive Login
           ▼
┌─────────────────────┐
│  Azure AD           │
│  (OAuth 2.0)        │
└──────────┬──────────┘
           │ 2. Returns Bearer Token
           ▼
┌─────────────────────┐
│  Console App        │
│  (API Client)       │
└──────────┬──────────┘
           │ 3. HTTP POST with Bearer Token
           ▼
┌─────────────────────┐
│  ASP.NET API        │
│  (JWT Validation)   │
└──────────┬──────────┘
           │ 4. On-Behalf-Of (OBO) Flow
           ▼
┌─────────────────────┐
│  Azure AD           │
│  (Token Exchange)   │
└──────────┬──────────┘
           │ 5. Returns Graph API Token
           ▼
┌─────────────────────┐
│  ASP.NET API        │
│  (API Call)         │
└──────────┬──────────┘
           │ 6. GET/POST with Graph Token
           ▼
┌─────────────────────┐
│  Microsoft Graph/   │
│  Copilot API        │
│  (SharePoint)       │
└─────────────────────┘
```

## Prerequisites

1. **.NET 8.0 SDK** or later
2. **Azure AD Tenant** with appropriate permissions
3. **Two Azure AD App Registrations**:
   - One for the Console App (Public Client)
   - One for the API (Confidential Client)

## Azure AD Setup

### Step 1: Create App Registration for Console App

1. Go to Azure Portal → Azure Active Directory → App registrations
2. Click "New registration"
3. Configure:
   - **Name**: CopilotTokenConsoleApp
   - **Supported account types**: Accounts in this organizational directory only
   - **Redirect URI**: Public client/native → `http://localhost`
4. Click "Register"
5. Note the **Application (client) ID** and **Directory (tenant) ID**

### Step 2: Create App Registration for API

1. Create another app registration:
   - **Name**: CopilotRetrievalAPI
2. After creation:
   - Go to "Certificates & secrets" → "New client secret"
   - Copy the secret value immediately (you won't see it again)
   - Note the **Application (client) ID**

### Step 3: Configure API Permissions

**For Console App:**
1. Go to "API permissions"
2. Click "Add a permission"
3. Select "My APIs" → Choose your API app registration
4. Select delegated permissions you've exposed
5. Click "Add permissions"
6. Click "Grant admin consent" (if you have admin rights)

**For API App:**
1. Go to "Expose an API"
2. Click "Add a scope"
3. Create a scope (e.g., `access_as_user`)
4. Go to "API permissions"
5. Add "Microsoft Graph" permissions:
   - `Sites.Read.All` (Delegated)
   - `Files.Read.All` (Delegated)
6. Grant admin consent

### Step 4: Configure API Authentication

1. In the API app registration, go to "Authentication"
2. Enable "Access tokens" and "ID tokens" under Implicit grant
3. Add platform → Web → Redirect URI: `https://localhost:5001/signin-oidc` (if needed)

### Step 5: Enable On-Behalf-Of Flow

1. In the API app registration, go to "Expose an API"
2. Note the Application ID URI (e.g., `api://your-api-client-id`)
3. This will be used as the scope in the console app

## Configuration

The solution uses `appsettings.json` and `appsettings.Local.json` for configuration following .NET best practices.

### Quick Setup

1. **Copy template files:**
   ```bash
   cd CopilotTokenApp
   cp appsettings.json appsettings.Local.json
   
   cd ../CopilotApiEndpoint
   cp appsettings.json appsettings.Local.json
   ```

2. **Edit `appsettings.Local.json` files** with your actual Azure AD values

See **[CONFIGURATION.md](./CONFIGURATION.md)** for complete details.

### Console App Configuration (`CopilotTokenApp/appsettings.Local.json`)

Create and edit `appsettings.Local.json`:

```json
{
  "AzureAd": {
    "TenantId": "YOUR_TENANT_ID",
    "ClientId": "YOUR_CONSOLE_APP_CLIENT_ID",
    "Scopes": [
      "api://YOUR_API_CLIENT_ID/.default"
    ]
  },
  "Api": {
    "BaseUrl": "https://localhost:5001",
    "Endpoint": "/api/copilot/retrieve"
  }
}
```

**Important:** Never commit `appsettings.Local.json` - it's excluded by `.gitignore`.

### API Configuration (`CopilotApiEndpoint/appsettings.Local.json`)

Create and edit `appsettings.Local.json`:

```json
{
  "AzureAd": {
    "TenantId": "YOUR_TENANT_ID",
    "ClientId": "YOUR_API_CLIENT_ID",
    "ClientSecret": "YOUR_CLIENT_SECRET"
  }
}
```

**Security:** Store production secrets in Azure Key Vault, not in files.

## Building and Running

### Build the API

```bash
cd CopilotApiEndpoint
dotnet restore
dotnet build
dotnet run
```

The API will start on `https://localhost:5001` (or as configured in launchSettings.json)

### Build and Run the Console App

```bash
cd CopilotTokenApp
dotnet restore
dotnet build
dotnet run
```

## How It Works

### Console App Flow

1. **Authentication**: Uses MSAL (Microsoft Authentication Library) to authenticate the user interactively
2. **Token Acquisition**: 
   - First attempts to get token silently from cache
   - If not available, opens browser for interactive login
   - Requests token with scopes for your API
3. **API Call**: Makes HTTP POST request to your API with bearer token in Authorization header

### API Flow

1. **Token Validation**: ASP.NET JWT middleware validates the incoming bearer token
2. **Authorization**: `[Authorize]` attribute ensures only authenticated requests proceed
3. **On-Behalf-Of (OBO) Flow**: 
   - Takes the user's token from the console app
   - Exchanges it for a new token with permissions to call Microsoft Graph
   - Uses confidential client credentials (client secret)
4. **Graph API Call**: Uses the new token to call Microsoft Graph/Copilot Retrieval API
5. **Response**: Returns SharePoint data to the console app

## Key Concepts

### OAuth 2.0 Flows Used

1. **Authorization Code Flow with PKCE** (Console App): Interactive user authentication using PKCE (Proof Key for Code Exchange) to prevent authorization code interception attacks
2. **On-Behalf-Of (OBO) Flow** (API): Maintains user context while accessing downstream APIs

### Bearer Token Management

- **Console App Token**: Represents the authenticated user with permissions to call your API
- **Graph API Token**: Represents the user with permissions to access Microsoft Graph/SharePoint
- **Token Lifetime**: Tokens typically expire after 1 hour
- **Token Caching**: MSAL automatically caches tokens and refreshes them when needed

### Security Considerations

1. **Never expose client secrets** in console applications (use public client flow)
2. **Always validate tokens** on the API side
3. **Use HTTPS** for all production communications
4. **Store secrets securely** (Azure Key Vault recommended for production)
5. **Implement proper error handling** for token expiration and refresh

## Testing

### Test the API Directly

You can test with curl once you have a bearer token:

```bash
curl -X POST https://localhost:5001/api/copilot/retrieve \
  -H "Authorization: Bearer YOUR_TOKEN_HERE" \
  -H "Content-Type: application/json" \
  -d '{
    "siteId": "your-site-id",
    "listId": "your-list-id",
    "itemId": "your-item-id"
  }'
```

### Swagger UI

When running in Development mode, navigate to:
```
https://localhost:5001/swagger
```

## Troubleshooting

### Common Issues

**"AADSTS650051: Application requires access to a resource the user has not consented to"**
- Solution: Ensure admin consent is granted for API permissions

**"401 Unauthorized" from API**
- Check that the token audience matches your API's client ID
- Verify JWT Bearer authentication is configured correctly
- Ensure the token hasn't expired

**"AADSTS70011: The provided value for the input parameter 'scope' is not valid"**
- Verify the scope format is correct: `api://YOUR_API_CLIENT_ID/.default`
- Ensure the API has exposed this scope

**Browser doesn't open for interactive login**
- Try running as administrator
- Check firewall settings
- Manually navigate to the authentication URL if displayed

## Next Steps

1. **Implement Token Caching**: MSAL handles this automatically, but you can customize it
2. **Add Refresh Token Logic**: Handle token expiration gracefully
3. **Implement Retry Logic**: For transient failures
4. **Add Logging**: Use ILogger for comprehensive diagnostics
5. **Secure Configuration**: Move secrets to Azure Key Vault
6. **Error Handling**: Implement comprehensive error handling for production

## Additional Resources

- [Microsoft Identity Platform Documentation](https://docs.microsoft.com/en-us/azure/active-directory/develop/)
- [MSAL.NET Documentation](https://docs.microsoft.com/en-us/azure/active-directory/develop/msal-overview)
- [Microsoft Graph API Documentation](https://docs.microsoft.com/en-us/graph/)
- [On-Behalf-Of Flow](https://docs.microsoft.com/en-us/azure/active-directory/develop/v2-oauth2-on-behalf-of-flow)

## License

This is sample code for educational purposes.
