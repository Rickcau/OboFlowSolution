# Azure AD OAuth & Copilot Retrieval API - Complete Solution

## 🎯 Project Overview

This is a complete .NET solution demonstrating OAuth 2.0 authentication, bearer token management, and Microsoft 365 Copilot Retrieval API integration. The solution consists of:

1. **Console Application** - Authenticates users and calls the API
2. **ASP.NET API** - Validates tokens and calls Microsoft Graph/Copilot API
3. **Comprehensive Documentation** - Setup, architecture, and testing guides

## 📁 Solution Structure

```
CopilotOAuthSolution/
│
├── CopilotTokenApp/                    # Console Application
│   ├── Program.cs                      # Main application with OAuth flow
│   ├── appsettings.json               # Configuration template (commit)
│   ├── appsettings.Local.json         # Your secrets (NEVER commit)
│   └── CopilotTokenApp.csproj         # Project file with dependencies
│
├── CopilotApiEndpoint/                 # ASP.NET Web API
│   ├── Program.cs                      # API with JWT validation & OBO flow
│   ├── appsettings.json               # Configuration template (commit)
│   ├── appsettings.Local.json         # Your secrets (NEVER commit)
│   └── CopilotApiEndpoint.csproj      # Project file with dependencies
│
├── Documentation/
│   ├── README.md                       # Complete documentation
│   ├── QUICKSTART.md                   # 5-minute setup guide
│   ├── CONFIGURATION.md                # Configuration management guide
│   ├── ARCHITECTURE.md                 # Detailed architecture & flows
│   ├── TESTING.md                      # Testing & validation guide
│   ├── SETUP-SCRIPTS.md                # (DEPRECATED - use appsettings)
│   └── GLOSSARY.md                     # Acronyms and terms defined
│
├── Scripts/                            # (DEPRECATED - use appsettings)
│   ├── setup-config.ps1               # PowerShell script (not needed)
│   └── setup-config.sh                # Bash script (not needed)
│
├── .gitignore                          # Excludes *.Local.json files
│
└── CopilotOAuthSolution.sln           # Visual Studio solution file
```

## 🚀 Quick Start (5 Minutes)

### Option 1: Fastest Path
1. Read **[QUICKSTART.md](./QUICKSTART.md)**
2. Follow the step-by-step instructions
3. Run the solution

### Option 2: Full Setup
1. Review **[README.md](./README.md)** for complete details
2. Set up Azure AD app registrations
3. Configure both projects
4. Run and test

## 📚 Documentation Files

### [README.md](./README.md)
**Purpose**: Complete project documentation
**Contains**:
- Detailed architecture overview with diagrams
- Step-by-step Azure AD setup
- Configuration instructions
- Building and running guide
- OAuth 2.0 flow explanations
- Security considerations
- Troubleshooting guide

**When to use**: First-time setup, understanding the complete solution

---

### [GLOSSARY.md](./GLOSSARY.md)
**Purpose**: Define all acronyms and technical terms
**Contains**:
- PKCE (Proof Key for Code Exchange) explained
- OBO (On-Behalf-Of) explained
- JWT, MSAL, OAuth terms
- Authentication vs Authorization
- Common error codes
- Quick reference table

**When to use**: Any time you see an unfamiliar acronym or term

---

### [QUICKSTART.md](./QUICKSTART.md)
**Purpose**: Get running in 5 minutes
**Contains**:
- Minimal Azure AD setup steps
- Quick configuration changes (appsettings.Local.json)
- Simple run commands
- Expected output examples
- Common issues and quick fixes

**When to use**: You want to see it working immediately

---

### [CONFIGURATION.md](./CONFIGURATION.md)
**Purpose**: Complete configuration management guide
**Contains**:
- appsettings.json vs appsettings.Local.json explained
- Strongly-typed configuration classes
- Security best practices for secrets
- Finding Azure AD values
- Team collaboration patterns
- Production deployment options

**When to use**: Setting up configuration, managing secrets, team onboarding

---

### [ARCHITECTURE.md](./ARCHITECTURE.md)
**Purpose**: Deep dive into OAuth flows and architecture
**Contains**:
- Authorization Code Flow with PKCE details
- On-Behalf-Of (OBO) Flow explanation
- Token types and lifecycle
- Security considerations
- Performance optimization strategies
- Scalability patterns
- Monitoring and observability

**When to use**: Understanding the technical implementation, production planning

---

### [TESTING.md](./TESTING.md)
**Purpose**: Comprehensive testing strategies
**Contains**:
- Unit testing examples
- Integration testing approaches
- Manual testing scenarios
- Performance testing with k6
- Security testing checklist
- Monitoring validation
- Production readiness checklist

**When to use**: Quality assurance, production deployment preparation

---

### [SETUP-SCRIPTS.md](./SETUP-SCRIPTS.md)
**Purpose**: Configuration automation scripts guide
**Contains**:
- What the setup scripts do (step-by-step)
- How to run setup-config.ps1 (Windows)
- How to run setup-config.sh (Linux/Mac)
- Environment variable management
- Troubleshooting script issues
- Manual configuration alternatives

**When to use**: First-time setup, configuring environment variables, team onboarding

## 🔧 Project Files

### Console Application Files

#### **CopilotTokenApp/Program.cs**
Main console application that:
- Authenticates users with Azure AD using MSAL.NET
- Acquires bearer tokens (interactive and silent)
- Calls the ASP.NET API with the token
- Handles errors and displays results

**Key Features**:
- Interactive authentication with browser
- Token caching for performance
- Automatic token refresh
- Comprehensive error handling

---

#### **CopilotTokenApp/AppConfiguration.cs**
Configuration helper class that:
- Manages application settings
- Supports environment variables
- Validates configuration
- Provides secure display of sensitive data

**Usage**:
```csharp
var config = AppConfiguration.LoadFromEnvironment();
// or
var config = AppConfiguration.CreateDirect(clientId, tenantId, apiClientId);
```

---

#### **CopilotTokenApp/CopilotTokenApp.csproj**
Project file with NuGet package references:
- `Microsoft.Identity.Client` (MSAL for authentication)
- `System.Net.Http.Json` (JSON HTTP extensions)

### API Files

#### **CopilotApiEndpoint/Program.cs**
ASP.NET minimal API that:
- Validates JWT bearer tokens
- Implements On-Behalf-Of (OBO) flow
- Calls Microsoft Graph/Copilot Retrieval API
- Returns SharePoint data

**Key Components**:
- JWT Bearer authentication middleware
- CopilotController with `/api/copilot/retrieve` endpoint
- OBO token exchange implementation
- Microsoft Graph API integration

---

#### **CopilotApiEndpoint/appsettings.json**
Configuration file containing:
- Azure AD tenant information
- Client ID and secret
- Logging configuration

**⚠️ Security Note**: Client secrets should be in Azure Key Vault for production

---

#### **CopilotApiEndpoint/CopilotApiEndpoint.csproj**
Project file with NuGet package references:
- `Microsoft.AspNetCore.Authentication.JwtBearer` (JWT validation)
- `Microsoft.Identity.Client` (MSAL for OBO flow)
- `Swashbuckle.AspNetCore` (Swagger/OpenAPI)

## 🛠️ Configuration Scripts

### **setup-config.ps1** (Windows)
PowerShell script to:
- Interactively gather Azure AD configuration
- Set environment variables (session and user-level)
- Display configuration summary

**Usage**:
```powershell
.\setup-config.ps1
```

---

### **setup-config.sh** (Linux/Mac)
Bash script to:
- Interactively gather Azure AD configuration
- Create `.env` file with exports
- Optionally add to `~/.bashrc`

**Usage**:
```bash
chmod +x setup-config.sh
./setup-config.sh
source .env
```

## 🔑 Key Concepts

### OAuth 2.0 Flows

**Authorization Code Flow with PKCE (Proof Key for Code Exchange)** (Console App)
- User authenticates interactively
- Browser-based login
- PKCE prevents authorization code interception attacks
- Secure for public clients
- No client secret needed

**On-Behalf-Of (OBO) Flow** (API)
- Maintains user context
- Exchanges user token for Graph token
- Requires confidential client
- Uses client secret

### Token Types

**Access Token**
- Short-lived (1 hour)
- Bearer token for API authentication
- Contains user claims and permissions
- JWT format

**Refresh Token**
- Long-lived (days/months)
- Used to get new access tokens
- Handled automatically by MSAL
- Encrypted in token cache

## 🔒 Security Best Practices Implemented

✅ **PKCE (Proof Key for Code Exchange) for public clients** - Prevents code interception
✅ **Token validation** - JWT signature and claims verification
✅ **HTTPS only** - Encrypted communications
✅ **Least privilege** - Minimal required scopes
✅ **Token caching** - Secure, encrypted storage
✅ **Client secrets protection** - Never in source code
✅ **Error handling** - No information leakage

## 📋 Prerequisites

- .NET 8.0 SDK or later
- Azure subscription with Azure AD
- Permissions to create app registrations
- (Optional) Visual Studio 2022 or VS Code

## 🎓 Learning Path

### Beginner
1. Start with **QUICKSTART.md**
2. Get the solution running
3. Observe the token flow
4. Make simple modifications

### Intermediate
1. Read **README.md** thoroughly
2. Understand OAuth flows
3. Customize the API endpoint
4. Add error handling
5. Review **TESTING.md**

### Advanced
1. Study **ARCHITECTURE.md** in depth
2. Implement distributed caching
3. Add Application Insights
4. Implement rate limiting
5. Deploy to Azure
6. Set up CI/CD pipeline

## 🚢 Deployment Recommendations

### Development
- Use development certificates
- Store secrets in `appsettings.Development.json`
- Run locally on `localhost`

### Staging
- Use Azure App Service
- Store secrets in Azure Key Vault
- Enable Application Insights
- Use managed identities

### Production
- Use Azure App Service or AKS
- All secrets in Azure Key Vault
- Full monitoring and alerting
- Auto-scaling enabled
- Geo-redundancy configured
- Disaster recovery plan

## 🐛 Common Issues

| Issue | Quick Fix | Documentation |
|-------|-----------|---------------|
| Browser doesn't open | Copy URL manually | QUICKSTART.md |
| 401 Unauthorized | Check token audience | README.md |
| Certificate error | Trust dev cert: `dotnet dev-certs https --trust` | README.md |
| Missing permissions | Grant admin consent | QUICKSTART.md |
| OBO flow fails | Verify client secret | ARCHITECTURE.md |

## 📞 Support & Resources

### Documentation in This Solution
- [QUICKSTART.md](./QUICKSTART.md) - Fast setup
- [README.md](./README.md) - Complete guide
- [ARCHITECTURE.md](./ARCHITECTURE.md) - Technical details
- [TESTING.md](./TESTING.md) - Quality assurance

### Microsoft Resources
- [Microsoft Identity Platform](https://docs.microsoft.com/azure/active-directory/develop/)
- [MSAL.NET Documentation](https://docs.microsoft.com/azure/active-directory/develop/msal-overview)
- [Microsoft Graph API](https://docs.microsoft.com/graph/overview)

### Community
- [Stack Overflow - MSAL.NET](https://stackoverflow.com/questions/tagged/msal.net)
- [Microsoft Q&A](https://docs.microsoft.com/answers/)

## 🎯 Next Steps

After getting the basic solution running:

1. **Customize for your needs**
   - Modify API endpoints
   - Add business logic
   - Integrate with your services

2. **Enhance security**
   - Implement Azure Key Vault
   - Add request validation
   - Enable rate limiting

3. **Improve observability**
   - Add Application Insights
   - Implement structured logging
   - Set up alerts

4. **Scale for production**
   - Deploy to Azure
   - Configure auto-scaling
   - Implement caching

5. **Automate**
   - Set up CI/CD
   - Automated testing
   - Infrastructure as Code

## 📄 License

This is sample code for educational and demonstration purposes.

## 🙏 Acknowledgments

Built using:
- Microsoft Identity Platform
- MSAL.NET
- ASP.NET Core
- Microsoft Graph API

---

**Ready to get started?** Open [QUICKSTART.md](./QUICKSTART.md) and follow the steps!

**Need more details?** See [README.md](./README.md) for the complete guide.

**Want to understand the internals?** Read [ARCHITECTURE.md](./ARCHITECTURE.md).

**Preparing for production?** Check [TESTING.md](./TESTING.md).
