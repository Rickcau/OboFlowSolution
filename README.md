# OBO Async Operations - OAuth Token Management for Delayed Operations

This solution demonstrates how to properly handle **delayed operations in OAuth On-Behalf-Of (OBO) flow** when Microsoft Graph API returns rate limits (HTTP 429). 

## The Challenge

Your backend service needs to call Microsoft Graph API on behalf of a user, but encounters rate limits. After retries fail, you need to queue the operation for later execution. **The question is: How do you authenticate as that user when the retry executes hours later?**

## The Solution

This repository shows the **correct approach**: Store user context (not tokens) and request fresh tokens when retries execute.

## Architecture Overview

```mermaid
sequenceDiagram
    participant User
    participant AuthApp
    participant OboGraphApi
    participant GraphAPI
    participant Queue

    User->>AuthApp: Request with authentication
    AuthApp->>OboGraphApi: Call API with user token
    OboGraphApi->>GraphAPI: Exchange token (OBO flow)
    GraphAPI->>OboGraphApi: 429 Rate Limit Error
    
    Note over OboGraphApi,Queue: Schedule for Later
    OboGraphApi->>Queue: Enqueue {userId, operation, details}
    OboGraphApi->>AuthApp: Return "scheduled for retry"
    
    Note over Queue,AuthApp: Later Execution (hours later)
    Queue->>OboGraphApi: Time to retry operation
    OboGraphApi->>AuthApp: Request fresh token for userId
    AuthApp->>OboGraphApi: Return fresh user token
    OboGraphApi->>GraphAPI: Execute with new token
    GraphAPI->>OboGraphApi: Success (200 OK)
```

## Why This Approach Works

✅ **Security**: No sensitive tokens stored in queues  
✅ **Compliance**: Respects user session lifecycle  
✅ **Fresh Permissions**: New tokens reflect current user state  
✅ **Audit Trail**: Proper tracking of operations  

## Quick Start

1. **Setup Configuration**: Follow [QUICKSTART.md](Documentation/QUICKSTART.md) for 5-minute setup
2. **Run the Services**: Start AuthApp and OboGraphApi
3. **Test the Flow**: Trigger a Graph API call that gets rate limited

## Projects

- **AuthApp**: Handles user authentication and token management
- **OboGraphApi**: Backend service that calls Microsoft Graph with OBO flow

## Key Documentation

- 📚 [**START HERE**](Documentation/START-HERE.md) - Begin your journey
- ⚡ [**Quick Setup**](Documentation/QUICKSTART.md) - Get running in 5 minutes  
- 🔧 [**Technical Deep Dive**](Documentation/obo-token-management-async-operations.md) - Core implementation details
- 🏗️ [**Architecture**](Documentation/ARCHITECTURE.md) - System design and patterns
- 📖 [**Full Documentation Index**](Documentation/INDEX.md) - Complete documentation overview

## Production Considerations

This is a **reference implementation** demonstrating the pattern. For production use:
- Implement proper queue systems (Azure Service Bus, RabbitMQ, etc.)
- Add comprehensive error handling and retry policies  
- Include monitoring and alerting for token refresh failures
- Consider token caching strategies for high-volume scenarios

---

**Built for developers facing OAuth complexity in distributed systems.**