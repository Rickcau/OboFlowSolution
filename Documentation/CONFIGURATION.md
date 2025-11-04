# Configuration Guide - Using appsettings.json

This solution uses `appsettings.json` and `appsettings.Local.json` for configuration management following .NET best practices.

## Overview

### Configuration Files

| File | Purpose | Source Control | When to Use |
|------|---------|----------------|-------------|
| `appsettings.json` | Default/template configuration | ✅ Committed to Git | Placeholder values, documentation |
| `appsettings.Local.json` | Local development secrets | ❌ **NEVER commit** | Your actual Azure AD values |

### Why This Approach?

✅ **Standard .NET pattern** - Follows Microsoft conventions
✅ **Layered configuration** - appsettings.Local.json overrides appsettings.json
✅ **Type-safe** - Strongly-typed settings classes
✅ **IntelliSense support** - IDE autocomplete for configuration
✅ **No environment variables** - Everything in JSON files
✅ **Git-safe** - Local files automatically excluded via .gitignore

## Configuration Structure

### Console Application

```
CopilotTokenApp/
├── appsettings.json          ← Template (commit this)
├── appsettings.Local.json    ← Your values (NEVER commit)
├── Program.cs
└── CopilotTokenApp.csproj
```

### API Application

```
CopilotApiEndpoint/
├── appsettings.json          ← Template (commit this)
├── appsettings.Local.json    ← Your values (NEVER commit)
├── Program.cs
└── CopilotApiEndpoint.csproj
```

## Console App Configuration

### appsettings.json (Template)

This file contains placeholders and is committed to source control:

```json
{
  "AzureAd": {
    "Instance": "https://login.microsoftonline.com/",
    "TenantId": "{your-tenant-id}",
    "ClientId": "{your-console-app-client-id}",
    "Scopes": [
      "api://{your-api-client-id}/.default"
    ]
  },
  "Api": {
    "BaseUrl": "https://localhost:5001",
    "Endpoint": "/api/copilot/retrieve"
  },
  "SharePoint": {
    "SiteId": "your-site-id",
    "ListId": "your-list-id",
    "ItemId": "1",
    "SiteUrl": "https://yourtenant.sharepoint.com/sites/yoursite"
  }
}
```

### appsettings.Local.json (Your Values)

Create this file with your actual values - **NEVER commit this file**:

```json
{
  "AzureAd": {
    "TenantId": "12345678-1234-1234-1234-123456789abc",
    "ClientId": "abcdef12-3456-7890-abcd-ef1234567890",
    "Scopes": [
      "api://your-actual-api-client-id/.default"
    ]
  },
  "Api": {
    "BaseUrl": "https://localhost:5001",
    "Endpoint": "/api/copilot/retrieve"
  },
  "SharePoint": {
    "SiteId": "contoso.sharepoint.com,12345678-1234-1234-1234-123456789abc,87654321-4321-4321-4321-abcdef123456",
    "ListId": "your-list-guid",
    "ItemId": "1",
    "SiteUrl": "https://contoso.sharepoint.com/sites/marketing"
  }
}
```

## API Configuration

### appsettings.json (Template)

```json
{
  "AzureAd": {
    "Instance": "https://login.microsoftonline.com/",
    "TenantId": "{your-tenant-id}",
    "ClientId": "{your-api-client-id}",
    "ClientSecret": "placeholder-replace-in-local",
    "Audience": "api://{your-api-client-id}"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

### appsettings.Local.json (Your Values)

```json
{
  "AzureAd": {
    "TenantId": "12345678-1234-1234-1234-123456789abc",
    "ClientId": "fedcba09-8765-4321-0fed-cba987654321",
    "ClientSecret": "your-actual-client-secret-value-here",
    "Audience": "api://fedcba09-8765-4321-0fed-cba987654321"
  }
}
```

## Setup Steps

### Step 1: Copy Template Files

```bash
# Console App
cd CopilotTokenApp
cp appsettings.json appsettings.Local.json

# API
cd CopilotApiEndpoint
cp appsettings.json appsettings.Local.json
```

### Step 2: Edit appsettings.Local.json Files

#### For Console App:

1. Open `CopilotTokenApp/appsettings.Local.json`
2. Replace placeholder values:
   - `TenantId`: Your Azure AD Tenant ID
   - `ClientId`: Your Console App Client ID (from Azure AD)
   - `Scopes`: Your API Client ID in the scope format
   - `Api.BaseUrl`: Your API URL (keep localhost for dev)
   - `SharePoint.*`: Your SharePoint site details

#### For API:

1. Open `CopilotApiEndpoint/appsettings.Local.json`
2. Replace placeholder values:
   - `TenantId`: Your Azure AD Tenant ID
   - `ClientId`: Your API App Client ID (from Azure AD)
   - `ClientSecret`: Your API App Client Secret (from Azure AD)

### Step 3: Verify .gitignore

Ensure `.gitignore` includes:

```gitignore
# CRITICAL: Never commit local configuration
**/appsettings.Local.json
*.Local.json
```

This prevents accidentally committing secrets to source control.

## Configuration Loading

### How It Works

The application loads configuration in this order:

1. **appsettings.json** (base configuration)
2. **appsettings.Local.json** (overrides base)

Values in `appsettings.Local.json` override matching values in `appsettings.json`.

### In Code

```csharp
// Configuration is loaded automatically
var builder = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

var configuration = builder.Build();

// Bind to strongly-typed classes
var settings = new AppSettings();
configuration.Bind(settings);

// Access values
string tenantId = settings.AzureAd.TenantId;
string clientId = settings.AzureAd.ClientId;
```

## Strongly-Typed Configuration Classes

The solution uses strongly-typed configuration classes for type safety and IntelliSense:

```csharp
public class AppSettings
{
    public AzureAdSettings AzureAd { get; set; }
    public ApiSettings Api { get; set; }
    public SharePointSettings SharePoint { get; set; }
}

public class AzureAdSettings
{
    public string Instance { get; set; }
    public string TenantId { get; set; }
    public string ClientId { get; set; }
    public string[] Scopes { get; set; }
}

public class ApiSettings
{
    public string BaseUrl { get; set; }
    public string Endpoint { get; set; }
}

public class SharePointSettings
{
    public string SiteId { get; set; }
    public string ListId { get; set; }
    public string ItemId { get; set; }
    public string SiteUrl { get; set; }
}
```

## Configuration Validation

The application validates configuration on startup:

```csharp
private static void ValidateConfiguration()
{
    // Check for placeholder values
    if (_settings.AzureAd.TenantId.Contains("{"))
    {
        throw new InvalidOperationException(
            "TenantId is not configured. Please update appsettings.Local.json");
    }
    
    // Additional validations...
}
```

If configuration is invalid, you'll see a clear error message:

```
✗ Configuration Error: TenantId is not configured. Please update appsettings.Local.json
  Please check your appsettings.Local.json file
```

## Finding Your Azure AD Values

### Tenant ID
1. Go to Azure Portal → Azure Active Directory
2. Click "Overview"
3. Copy "Tenant ID" (GUID format)

### Console App Client ID
1. Go to Azure Portal → Azure Active Directory → App registrations
2. Click your Console App registration
3. Copy "Application (client) ID"

### API Client ID
1. Go to Azure Portal → Azure Active Directory → App registrations
2. Click your API App registration
3. Copy "Application (client) ID"

### API Client Secret
1. Go to your API App registration
2. Click "Certificates & secrets"
3. Click "New client secret"
4. Copy the VALUE (not the Secret ID)
5. ⚠️ **Store immediately** - you can't see it again!

### SharePoint Site ID
Run this PowerShell command:
```powershell
Connect-PnPOnline -Url "https://yourtenant.sharepoint.com/sites/yoursite"
Get-PnPSite | Select Id
```

Or use Microsoft Graph API:
```
GET https://graph.microsoft.com/v1.0/sites/{tenant}.sharepoint.com:/sites/{sitename}
```

## Security Best Practices

### ✅ DO

- ✅ Keep `appsettings.json` with placeholders in source control
- ✅ Add `appsettings.Local.json` to `.gitignore`
- ✅ Use Azure Key Vault for production secrets
- ✅ Rotate client secrets regularly (every 90 days recommended)
- ✅ Use different values for dev/test/prod environments
- ✅ Share configuration structure, not actual values

### ❌ DON'T

- ❌ Never commit `appsettings.Local.json` to Git
- ❌ Never commit client secrets
- ❌ Don't share `appsettings.Local.json` via email/chat
- ❌ Don't store production secrets in local files
- ❌ Don't use the same Client Secret across environments

## Different Environments

### Development (Local)
Use `appsettings.Local.json`:
```json
{
  "AzureAd": {
    "TenantId": "dev-tenant-id",
    "ClientId": "dev-client-id"
  }
}
```

### Testing
Create `appsettings.Test.json` (optional):
```json
{
  "AzureAd": {
    "TenantId": "test-tenant-id",
    "ClientId": "test-client-id"
  }
}
```

### Production
Use Azure Key Vault (recommended) or Azure App Service Configuration:
```csharp
builder.AddAzureKeyVault(
    new Uri($"https://{keyVaultName}.vault.azure.net/"),
    new DefaultAzureCredential());
```

## Troubleshooting

### "Configuration Error: TenantId is not configured"

**Problem:** `appsettings.Local.json` doesn't exist or has placeholder values.

**Solution:**
1. Create `appsettings.Local.json` from template
2. Replace `{your-tenant-id}` with actual GUID
3. Ensure file is in the same directory as `Program.cs`

### "Configuration file not found"

**Problem:** Configuration files not copied to output directory.

**Solution:** Check `.csproj` file has:
```xml
<ItemGroup>
  <None Update="appsettings.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
  <None Update="appsettings.Local.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

### "Values not loading from appsettings.Local.json"

**Problem:** File exists but values still show placeholders.

**Solutions:**
1. Verify file name is exactly `appsettings.Local.json` (case-sensitive on Linux/Mac)
2. Ensure file is valid JSON (use JSON validator)
3. Check file is in correct directory
4. Rebuild the project (`dotnet clean && dotnet build`)

### "Accidentally committed secrets"

**Problem:** Pushed `appsettings.Local.json` to Git.

**Solution (URGENT):**
```bash
# Remove from Git history
git rm --cached **/appsettings.Local.json
git commit -m "Remove local settings"
git push

# Rotate compromised secrets IMMEDIATELY
# 1. Go to Azure Portal
# 2. Delete old client secret
# 3. Generate new client secret
# 4. Update appsettings.Local.json with new secret
```

## Team Collaboration

### For Repository Owners

**What to commit:**
```
✅ appsettings.json (with placeholders)
✅ .gitignore (excluding Local files)
✅ README with setup instructions
✅ This configuration guide
```

**What NOT to commit:**
```
❌ appsettings.Local.json
❌ Any file with actual secrets
❌ Client secrets or API keys
```

### For Team Members

**Setup instructions for new team members:**

1. Clone repository
2. Copy configuration templates:
   ```bash
   cp appsettings.json appsettings.Local.json
   ```
3. Get Azure AD values from team lead (or create own)
4. Update `appsettings.Local.json` with actual values
5. Verify `.gitignore` excludes `*.Local.json`
6. Run the application

**Sharing configuration:**
- Share structure via committed `appsettings.json`
- Share actual values via secure channel (Azure Key Vault, password manager)
- Never via email, chat, or code review

## Migration from Environment Variables

If you have existing environment variables, convert to `appsettings.Local.json`:

**Old approach:**
```bash
export AZURE_CLIENT_ID="12345..."
export AZURE_TENANT_ID="67890..."
```

**New approach:**
```json
{
  "AzureAd": {
    "ClientId": "12345...",
    "TenantId": "67890..."
  }
}
```

## Production Deployment

### Azure App Service

Azure App Service can use **Configuration** instead of files:

1. Go to Azure Portal → App Service → Configuration
2. Add application settings:
   ```
   AzureAd__TenantId = your-tenant-id
   AzureAd__ClientId = your-client-id
   AzureAd__ClientSecret = your-secret
   ```
   Note the double underscore `__` for nested values.

### Azure Key Vault Integration

For production, use Azure Key Vault:

```csharp
builder.AddAzureKeyVault(
    new Uri("https://your-keyvault.vault.azure.net/"),
    new DefaultAzureCredential());
```

Store secrets as:
- `AzureAd--TenantId`
- `AzureAd--ClientId`
- `AzureAd--ClientSecret`

## Summary

### Key Points
- ✅ Use `appsettings.json` for templates (commit)
- ✅ Use `appsettings.Local.json` for secrets (never commit)
- ✅ Strongly-typed configuration classes
- ✅ Automatic validation on startup
- ✅ .gitignore protects secrets
- ✅ Standard .NET pattern

### Configuration Files Location
```
Console App: CopilotTokenApp/appsettings.Local.json
API:         CopilotApiEndpoint/appsettings.Local.json
```

### Quick Setup
1. Copy template: `cp appsettings.json appsettings.Local.json`
2. Edit: Replace placeholder values with actual Azure AD values
3. Run: `dotnet run`

---

**Next Steps:**
1. [Complete Azure AD Setup](./README.md#azure-ad-setup)
2. [Configure Both Applications](#setup-steps)
3. [Run and Test](./TESTING.md)
