# Configuration Setup Scripts Guide

This document explains the configuration setup scripts that help you quickly configure the solution without manually editing code files.

## Overview

The solution includes two setup scripts to automate configuration:

- **`setup-config.ps1`** - PowerShell script for Windows
- **`setup-config.sh`** - Bash script for Linux/macOS

Both scripts do the same thing but are tailored for their respective operating systems.

## What These Scripts Do

### Primary Function
These scripts **collect your Azure AD configuration and set environment variables** so you don't have to manually edit the code files.

### Specific Actions

1. **Interactive Prompts**: Asks you for:
   - Console App Client ID (from Azure AD)
   - Tenant ID (from Azure AD)
   - API Client ID (from Azure AD)
   - API Base URL (optional, defaults to `https://localhost:5001`)
   - API Endpoint path (optional, defaults to `/api/copilot/retrieve`)

2. **Constructs OAuth Scope**: Automatically creates the proper scope format:
   ```
   api://{your-api-client-id}/.default
   ```

3. **Sets Environment Variables**:
   - **Session-level** (immediate, current terminal only)
   - **User-level** (permanent, all future sessions) - optional

4. **Display Summary**: Shows all configured values for verification

### Environment Variables Set

| Variable | Purpose | Example Value |
|----------|---------|---------------|
| `AZURE_CLIENT_ID` | Console app identity | `12345678-1234-1234-1234-123456789abc` |
| `AZURE_TENANT_ID` | Your Azure AD tenant | `87654321-4321-4321-4321-abcdef123456` |
| `AZURE_SCOPES` | OAuth scopes | `api://your-api-id/.default` |
| `API_BASE_URL` | Your API's URL | `https://localhost:5001` |
| `API_ENDPOINT` | API endpoint path | `/api/copilot/retrieve` |

## Why Use These Scripts?

### Without Scripts (Manual Method)
```csharp
// You must edit Program.cs directly:
private static readonly string ClientId = "YOUR_CLIENT_ID"; // ← Edit this
private static readonly string TenantId = "YOUR_TENANT_ID"; // ← Edit this
private static readonly string[] Scopes = new[] { "api://YOUR_API_CLIENT_ID/.default" }; // ← Edit this
```

### With Scripts (Automated Method)
```csharp
// Code reads from environment variables:
var config = AppConfiguration.LoadFromEnvironment();
// All values come from environment variables set by the script
```

**Benefits:**
- ✅ No code editing required
- ✅ Configuration separated from code
- ✅ Easy to switch between environments (dev/test/prod)
- ✅ No risk of accidentally committing secrets to source control
- ✅ Faster setup process

## Usage Instructions

### Windows (PowerShell)

**Step 1:** Open PowerShell in the solution directory

**Step 2:** Run the script:
```powershell
.\setup-config.ps1
```

**Step 3:** Answer the prompts:
```
=== Azure AD OAuth Configuration Setup ===

Please provide your Azure AD configuration details:

Enter your Console App Client ID: 12345678-1234-1234-1234-123456789abc
Enter your Tenant ID: 87654321-4321-4321-4321-abcdef123456
Enter your API Client ID: abcdef12-3456-7890-abcd-ef1234567890
Enter API Base URL (default: https://localhost:5001): [press Enter for default]
Enter API Endpoint (default: /api/copilot/retrieve): [press Enter for default]
```

**Step 4:** Choose persistence:
```
Setting environment variables...
✓ Environment variables set for current session

Do you want to set these as user-level environment variables? (y/n): y
✓ User-level environment variables set
Note: You may need to restart your terminal/IDE to see these changes
```

**Step 5:** View summary:
```
=== Configuration Summary ===
AZURE_CLIENT_ID:    12345678-1234-1234-1234-123456789abc
AZURE_TENANT_ID:    87654321-4321-4321-4321-abcdef123456
AZURE_SCOPES:       api://abcdef12-3456-7890-abcd-ef1234567890/.default
API_BASE_URL:       https://localhost:5001
API_ENDPOINT:       /api/copilot/retrieve

Setup complete! You can now run the console application.
```

**Step 6:** Run the application:
```powershell
cd CopilotTokenApp
dotnet run
```

---

### Linux/macOS (Bash)

**Step 1:** Make the script executable:
```bash
chmod +x setup-config.sh
```

**Step 2:** Run the script:
```bash
./setup-config.sh
```

**Step 3:** Answer the prompts (same as Windows)

**Step 4:** The script creates a `.env` file:
```bash
✓ Created .env file
✓ Environment variables set for current session

To make these variables permanent, add the following line to your ~/.bashrc or ~/.zshrc:

source /path/to/solution/.env

Do you want to add this to your ~/.bashrc automatically? (y/n): y
✓ Added to ~/.bashrc
Run 'source ~/.bashrc' to load the configuration in your current session
```

**Step 5:** Load the configuration:
```bash
source .env  # For current session
# OR
source ~/.bashrc  # If you added it to bashrc
```

**Step 6:** Run the application:
```bash
cd CopilotTokenApp
dotnet run
```

## Script Behavior Details

### Input Validation

The scripts validate all required inputs:
- **Required fields**: Client ID, Tenant ID, API Client ID
  - Must not be empty
  - Will re-prompt if left blank
  
- **Optional fields**: API Base URL, API Endpoint
  - Can be left blank (uses defaults)
  - Press Enter to accept default values

### Scope Construction

The script automatically constructs the OAuth scope:
```
Input:  API Client ID = "abcd-1234"
Output: AZURE_SCOPES = "api://abcd-1234/.default"
```

This follows the Azure AD convention for API scopes.

### Environment Variable Levels

#### Session-Level (Temporary)
- **Windows**: Set in current PowerShell session only
- **Linux/Mac**: Set in current terminal session only
- **Duration**: Until you close the terminal
- **Use case**: Testing, temporary configuration

#### User-Level (Permanent)
- **Windows**: Set in Windows user environment variables
- **Linux/Mac**: Added to `~/.bashrc` (or `~/.zshrc`)
- **Duration**: Persists across sessions
- **Use case**: Regular development

## Using Environment Variables in Code

The `AppConfiguration.cs` class is designed to read these environment variables:

```csharp
public static AppConfiguration LoadFromEnvironment()
{
    return new AppConfiguration
    {
        ClientId = Environment.GetEnvironmentVariable("AZURE_CLIENT_ID"),
        TenantId = Environment.GetEnvironmentVariable("AZURE_TENANT_ID"),
        Scopes = new[] { Environment.GetEnvironmentVariable("AZURE_SCOPES") },
        ApiBaseUrl = Environment.GetEnvironmentVariable("API_BASE_URL"),
        ApiEndpoint = Environment.GetEnvironmentVariable("API_ENDPOINT")
    };
}
```

### In Program.cs

To use the environment variables, modify `Program.cs`:

**Before (hardcoded values):**
```csharp
private static readonly string ClientId = "YOUR_CLIENT_ID";
private static readonly string TenantId = "YOUR_TENANT_ID";
```

**After (using environment variables):**
```csharp
static async Task Main(string[] args)
{
    var config = AppConfiguration.LoadFromEnvironment();
    config.Validate(); // Ensures all required values are present
    
    // Use config.ClientId, config.TenantId, etc.
}
```

## Troubleshooting

### "Execution of scripts is disabled on this system" (Windows)

**Error:**
```
.\setup-config.ps1 : File cannot be loaded because running scripts is disabled on this system.
```

**Solution:**
```powershell
# Check current policy
Get-ExecutionPolicy

# Set to RemoteSigned (allows local scripts)
Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser

# Run the script again
.\setup-config.ps1
```

### Environment Variables Not Persisting (Windows)

**Problem:** After closing PowerShell, variables are gone.

**Solution:** 
- Run the script again
- When prompted "Do you want to set these as user-level environment variables?", choose **`y`**
- Restart your terminal/IDE after setting user-level variables

### Environment Variables Not Available (Linux/Mac)

**Problem:** After running the script, `echo $AZURE_CLIENT_ID` shows nothing.

**Solution:**
```bash
# Load the .env file in current session
source .env

# OR add to your shell profile permanently
echo "source $(pwd)/.env" >> ~/.bashrc
source ~/.bashrc
```

### Wrong Values Entered

**Solution:** Simply run the script again and enter correct values. The script will overwrite previous settings.

### Need to Use Different Configuration for Different Environments

**Solution:** Create multiple environment variable sets:

**Development:**
```powershell
# Set development variables
$env:AZURE_CLIENT_ID = "dev-client-id"
```

**Production:**
```powershell
# Set production variables
$env:AZURE_CLIENT_ID = "prod-client-id"
```

Or use different `.env` files:
```bash
# .env.dev
export AZURE_CLIENT_ID="dev-client-id"

# .env.prod
export AZURE_CLIENT_ID="prod-client-id"

# Load the one you need
source .env.dev  # or .env.prod
```

## Alternative: Manual Configuration

If you prefer not to use the scripts, you can:

### Option 1: Edit Program.cs Directly
```csharp
private static readonly string ClientId = "12345678-1234-1234-1234-123456789abc";
private static readonly string TenantId = "87654321-4321-4321-4321-abcdef123456";
```

### Option 2: Set Environment Variables Manually

**Windows:**
1. Search for "Environment Variables" in Windows
2. Click "Edit environment variables for your account"
3. Add each variable under "User variables"

**Linux/Mac:**
```bash
# Add to ~/.bashrc or ~/.zshrc
export AZURE_CLIENT_ID="12345678-1234-1234-1234-123456789abc"
export AZURE_TENANT_ID="87654321-4321-4321-4321-abcdef123456"
export AZURE_SCOPES="api://your-api-id/.default"
export API_BASE_URL="https://localhost:5001"
export API_ENDPOINT="/api/copilot/retrieve"

# Reload
source ~/.bashrc
```

## Security Considerations

### What's Safe
✅ Client IDs - These are public identifiers, safe to store in environment variables
✅ Tenant IDs - Also public identifiers
✅ Scopes - Permission names, not secrets
✅ API URLs - Configuration, not secrets

### What's NOT in These Scripts
❌ **Client Secrets** - Never store in environment variables for local development
❌ **Passwords** - Never in environment variables
❌ **Personal Access Tokens** - Should be in secure storage

### For Production
- Use **Azure Key Vault** for all secrets
- Use **Managed Identities** when possible
- Never commit `.env` files to source control
- Add `.env` to `.gitignore`

## Integration with CI/CD

These scripts are for local development. For CI/CD pipelines:

**GitHub Actions:**
```yaml
env:
  AZURE_CLIENT_ID: ${{ secrets.AZURE_CLIENT_ID }}
  AZURE_TENANT_ID: ${{ secrets.AZURE_TENANT_ID }}
```

**Azure DevOps:**
```yaml
variables:
  AZURE_CLIENT_ID: $(AzureClientId)
  AZURE_TENANT_ID: $(AzureTenantId)
```

## Summary

### What the Scripts Do
1. ✅ Collect Azure AD configuration interactively
2. ✅ Construct OAuth scopes automatically
3. ✅ Set environment variables (session and/or user-level)
4. ✅ Display configuration summary
5. ✅ Make setup fast and error-free

### When to Use
- ✅ Initial setup
- ✅ Switching between environments
- ✅ Team members setting up their dev environment
- ✅ When you don't want to edit code files

### When NOT to Use
- ❌ Production deployments (use Azure Key Vault)
- ❌ If you prefer hardcoded values for simplicity
- ❌ If your environment doesn't support scripts

---

**Next Steps After Running Setup Scripts:**
1. [Run the API](./README.md#build-and-run-the-api)
2. [Run the Console App](./README.md#build-and-run-the-console-app)
3. [Test the integration](./TESTING.md)
