# Setting Up appsettings.Local.json

## ⚠️ IMPORTANT: You Must Create This File

The `appsettings.Local.json` file is **NOT included in the repository** by design. You must create it yourself with your actual Azure AD values.

## Why It's Not Included

✅ **Security**: Prevents accidentally committing secrets to Git
✅ **`.gitignore` Protection**: `*.Local.json` files are automatically excluded
✅ **Personal Values**: Each developer has their own Azure AD credentials

## Setup Steps

### Console App (`CopilotTokenApp/`)

**Step 1:** Copy the template
```bash
cd CopilotTokenApp
cp appsettings.json appsettings.Local.json
```

**Step 2:** Edit `appsettings.Local.json` and replace ALL placeholder values:

```json
{
  "AzureAd": {
    "TenantId": "12345678-1234-1234-1234-123456789abc",        ← Your actual Tenant ID
    "ClientId": "abcdef12-3456-7890-abcd-ef1234567890",        ← Your Console App Client ID
    "Scopes": [
      "api://fedcba09-8765-4321-0fed-cba987654321/.default"   ← Your API App Client ID
    ]
  },
  "Api": {
    "BaseUrl": "https://localhost:5001",
    "Endpoint": "/api/copilot/retrieve"
  },
  "SharePoint": {
    "SiteId": "your-sharepoint-site-id",                       ← Optional: Your site ID
    "ListId": "your-list-id",                                  ← Optional: Your list ID
    "ItemId": "1",
    "SiteUrl": "https://yourtenant.sharepoint.com/sites/yoursite"
  }
}
```

**See example:** `appsettings.Local.json.example` (with fake GUIDs for reference)

---

### API (`CopilotApiEndpoint/`)

**Step 1:** Copy the template
```bash
cd CopilotApiEndpoint
cp appsettings.json appsettings.Local.json
```

**Step 2:** Edit `appsettings.Local.json` and replace ALL placeholder values:

```json
{
  "AzureAd": {
    "TenantId": "12345678-1234-1234-1234-123456789abc",        ← Your actual Tenant ID
    "ClientId": "fedcba09-8765-4321-0fed-cba987654321",        ← Your API App Client ID
    "ClientSecret": "a1B2c3D~4e5F6g7H8i9J0k_L.m1N2o3P4q5R6s7T8" ← Your API Client Secret
  }
}
```

**See example:** `appsettings.Local.json.example` (with fake secret for reference)

---

## Where to Find Your Values

### Tenant ID
1. Azure Portal → Azure Active Directory → Overview
2. Copy "Tenant ID"

### Console App Client ID
1. Azure Portal → Azure Active Directory → App registrations
2. Find your **Console App** registration
3. Copy "Application (client) ID"

### API App Client ID  
1. Azure Portal → Azure Active Directory → App registrations
2. Find your **API App** registration
3. Copy "Application (client) ID"

### API Client Secret
1. Azure Portal → Go to your **API App** registration
2. Certificates & secrets → Client secrets
3. Click "New client secret"
4. **COPY THE VALUE IMMEDIATELY** (you can't see it again!)

---

## Verification

After creating both files, verify:

### Console App Check
```bash
cd CopilotTokenApp
cat appsettings.Local.json | grep -v "your-" | grep -v "{your"
```
If you see GUIDs (not placeholder text), you're good! ✅

### API Check
```bash
cd CopilotApiEndpoint  
cat appsettings.Local.json | grep ClientSecret
```
Should show actual secret (not "placeholder") ✅

---

## File Structure

```
CopilotTokenApp/
├── appsettings.json                    ✅ COMMITTED (template)
├── appsettings.Local.json              ❌ YOU CREATE (not in repo)
├── appsettings.Local.json.example      ✅ COMMITTED (example with fake values)

CopilotApiEndpoint/
├── appsettings.json                    ✅ COMMITTED (template)
├── appsettings.Local.json              ❌ YOU CREATE (not in repo)
├── appsettings.Local.json.example      ✅ COMMITTED (example with fake values)
```

---

## What Gets Committed to Git?

### ✅ SAFE to Commit
- `appsettings.json` (template with placeholders)
- `appsettings.Local.json.example` (fake example values)
- `.gitignore` (protects Local files)
- All code files

### ❌ NEVER Commit
- `appsettings.Local.json` (your actual secrets)
- Any file with real Azure AD secrets
- Client secrets or API keys

The `.gitignore` file protects you:
```gitignore
**/appsettings.Local.json
*.Local.json
```

---

## Troubleshooting

### "Configuration Error: TenantId is not configured"
**Problem:** `appsettings.Local.json` doesn't exist or has placeholder values

**Solution:**
1. Create the file: `cp appsettings.json appsettings.Local.json`
2. Edit it with your actual Azure AD values
3. Ensure no `{your-...}` placeholders remain

### "File not found: appsettings.Local.json"
**Problem:** The file doesn't exist

**Solution:** Create it from the template (see steps above)

### Values Still Show Placeholders
**Problem:** You edited `appsettings.json` instead of `appsettings.Local.json`

**Solution:** 
- Edit `appsettings.Local.json` (not `appsettings.json`)
- `appsettings.json` should KEEP placeholders
- `appsettings.Local.json` should have REAL values

---

## Quick Reference

| File | Content | Commit? | Purpose |
|------|---------|---------|---------|
| `appsettings.json` | Placeholders like `{your-tenant-id}` | ✅ Yes | Template for team |
| `appsettings.Local.json` | Real GUIDs and secrets | ❌ NEVER | Your actual values |
| `appsettings.Local.json.example` | Fake GUIDs for reference | ✅ Yes | Shows structure |

---

## Summary

1. **Copy** `appsettings.json` to `appsettings.Local.json`
2. **Edit** `appsettings.Local.json` with real Azure AD values
3. **Never commit** `appsettings.Local.json` (protected by `.gitignore`)
4. **Run** the app - it will load values from `appsettings.Local.json`

**Next:** See [CONFIGURATION.md](./CONFIGURATION.md) for complete details
