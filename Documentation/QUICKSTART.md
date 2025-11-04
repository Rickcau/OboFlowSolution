# Quick Start Guide

Get up and running in 5 minutes with this simplified guide.

## Prerequisites Checklist

- [ ] .NET 8.0 SDK installed
- [ ] Access to Azure Portal with permissions to create app registrations
- [ ] Visual Studio 2022, VS Code, or JetBrains Rider (optional)

## Step 1: Azure AD Setup (5 minutes)

### Create Console App Registration

1. Go to [Azure Portal](https://portal.azure.com) → Azure Active Directory → App registrations
2. Click **"New registration"**
3. Fill in:
   - Name: `CopilotConsoleApp`
   - Supported account types: **Single tenant**
   - Redirect URI: **Public client/native** → `http://localhost`
4. Click **Register**
5. **Copy these values:**
   - Application (client) ID: `________________`
   - Directory (tenant) ID: `________________`

### Create API App Registration

1. Click **"New registration"** again
2. Fill in:
   - Name: `CopilotAPI`
   - Supported account types: **Single tenant**
3. Click **Register**
4. **Copy this value:**
   - Application (client) ID: `________________`

### Create Client Secret for API

1. In the API app registration, go to **"Certificates & secrets"**
2. Click **"New client secret"**
3. Description: `ConsoleAppSecret`
4. Expires: Choose a duration
5. Click **Add**
6. **Copy the VALUE immediately:** `________________`

### Expose API Scope

1. Still in API app registration, go to **"Expose an API"**
2. Click **"Add a scope"**
3. Accept the default Application ID URI
4. Scope name: `access_as_user`
5. Who can consent: **Admins and users**
6. Fill in display names and descriptions
7. Click **Add scope**

### Add API Permissions to Console App

1. Go back to Console App registration
2. Go to **"API permissions"**
3. Click **"Add a permission"**
4. Click **"My APIs"**
5. Select your API (`CopilotAPI`)
6. Check **`access_as_user`**
7. Click **Add permissions**
8. Click **"Grant admin consent for [Your Tenant]"** (if available)

### Add Graph Permissions to API

1. Go to API app registration
2. Go to **"API permissions"**
3. Click **"Add a permission"** → **Microsoft Graph** → **Delegated permissions**
4. Search and add:
   - `Sites.Read.All`
   - `Files.Read.All`
   - `User.Read`
5. Click **Add permissions**
6. Click **"Grant admin consent"**

## Step 2: Configure the Projects (2 minutes)

### Create Configuration Files

```bash
# Console App
cd CopilotTokenApp
cp appsettings.json appsettings.Local.json

# API  
cd ../CopilotApiEndpoint
cp appsettings.json appsettings.Local.json
```

### Update Console App

Edit `CopilotTokenApp/appsettings.Local.json`:

```json
{
  "AzureAd": {
    "TenantId": "YOUR_TENANT_ID",           // From step 1
    "ClientId": "YOUR_CONSOLE_CLIENT_ID",   // From step 1
    "Scopes": [
      "api://YOUR_API_CLIENT_ID/.default"   // Use API client ID
    ]
  }
}
```

### Update API

Edit `CopilotApiEndpoint/appsettings.Local.json`:

```json
{
  "AzureAd": {
    "TenantId": "YOUR_TENANT_ID",
    "ClientId": "YOUR_API_CLIENT_ID",
    "ClientSecret": "YOUR_CLIENT_SECRET"
  }
}
```

**Note:** `.gitignore` prevents `appsettings.Local.json` from being committed.

## Step 3: Run the Solution (1 minute)

### Terminal 1 - Start the API

```bash
cd CopilotApiEndpoint
dotnet restore
dotnet run
```

Wait for: `Now listening on: https://localhost:5001`

### Terminal 2 - Run Console App

```bash
cd CopilotTokenApp
dotnet restore
dotnet run
```

## Expected Output

### Console App

```
=== Azure AD Authentication & API Call Demo ===

Step 1: Authenticating with Azure AD...
  Opening browser for interactive login...
  Authenticated as: user@contoso.com
  Token expires: 11/1/2025 2:30:45 PM
✓ Successfully obtained bearer token
  Token (first 20 chars): eyJ0eXAiOiJKV1QiLCJ...

Step 2: Calling API endpoint...
  Endpoint: https://localhost:5001/api/copilot/retrieve
✓ API call successful!
  Status Code: OK
  Response: {"success":true,"message":"Successfully retrieved..."}

✓ Process completed successfully!
```

### API Logs

```
info: CopilotApiEndpoint.Controllers.CopilotController[0]
      Starting SharePoint retrieval via Copilot API
info: CopilotApiEndpoint.Controllers.CopilotController[0]
      Received bearer token (first 20 chars): eyJ0eXAiOiJKV1QiLCJ...
info: CopilotApiEndpoint.Controllers.CopilotController[0]
      Successfully obtained token for Copilot API
info: CopilotApiEndpoint.Controllers.CopilotController[0]
      Successfully retrieved item from SharePoint
```

## Troubleshooting

### "AADSTS700016: Application not found"
- Double-check the Client IDs are correct
- Ensure you're using the Console App Client ID in the console app
- Ensure you're using the API Client ID in the scope

### "AADSTS65001: The user or administrator has not consented"
- Go back to Azure Portal
- Grant admin consent for the permissions
- Try again

### "401 Unauthorized" from API
- Verify the API's `appsettings.json` has correct values
- Check that the token audience matches the API Client ID
- Ensure JWT Bearer authentication is configured

### Browser doesn't open for login
- The URL will be displayed in console
- Copy and paste it into your browser manually

## Next Steps

Once you have this working:

1. **Customize the API endpoint** to call actual Copilot Retrieval API
2. **Add error handling** for production scenarios
3. **Implement token caching** strategies
4. **Add logging** with Serilog or similar
5. **Move to Azure Key Vault** for secret management

## Need Help?

See the full `README.md` for:
- Detailed architecture explanation
- Security best practices
- Advanced configuration options
- Production deployment guidance
