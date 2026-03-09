# Email Bridge

Production-ready email bridge service with SMTP/IMAP functionality and token-based API for external applications.

## Architecture

**Three-Tier Design:**
- **Frontend**: React + Vite + TypeScript (http://localhost:5173)
- **Backend API**: ASP.NET Core 9.0 + SQLite (http://localhost:5000)
- **External Tools**: Token-based API authentication

## Features

### User Features (Frontend)
- User registration & JWT-based authentication
- Email settings configuration (SMTP + IMAP)
- Connection testing before saving
- API token management (create, revoke, rename)
- Token display (shown ONCE on creation)

### External API Features (Token Auth)
- Send emails with attachments
- Fetch messages (pagination, search)
- Get full message details
- List IMAP folders
- Move messages between folders
- Delete messages (trash or permanent)
- Mark messages as read/unread
- Create new folders
- Manual sync trigger

### Background Features
- Auto-sync emails every 5 minutes (configurable)
- Local message cache in SQLite
- Graceful error handling per account

## Quick Start

### Backend Setup

1. **Configure appsettings.json** (or use environment variables):
```json
{
  "Jwt": {
    "Secret": "your-super-secret-jwt-key-change-in-production-at-least-32-characters-long"
  },
  "Encryption": {
    "Key": "your-aes-256-encryption-key-32"
  }
}
```

2. **Run the API**:
```bash
cd EmailBridge.API
dotnet run
```

The API will:
- Apply database migrations automatically
- Start background email sync worker
- Listen on http://localhost:5000

### Frontend Setup (Coming Soon)

```bash
cd EmailBridge.UI
npm install
npm run dev
```

## External API Usage

### Authentication

All external API calls require these headers:
```
X-Api-Token: your-base64-token-here
X-Email: configured-email@example.com
```

### Example: Send Email

```bash
curl -X POST http://localhost:5000/api/external/send \
  -H "X-Api-Token: YOUR_TOKEN" \
  -H "X-Email: info@example.com" \
  -H "Content-Type: application/json" \
  -d '{
    "to": "recipient@example.com",
    "subject": "Test from Email Bridge",
    "body": "<h1>Hello</h1><p>This is a test email.</p>",
    "isHtml": true
  }'
```

### Example: Fetch Messages

```bash
curl -X GET "http://localhost:5000/api/external/messages?folder=INBOX&limit=10" \
  -H "X-Api-Token: YOUR_TOKEN" \
  -H "X-Email: info@example.com"
```

### Example: Search

```bash
curl -X GET "http://localhost:5000/api/external/messages?search=invoice&folder=INBOX" \
  -H "X-Api-Token: YOUR_TOKEN" \
  -H "X-Email: info@example.com"
```

## Security

- **User passwords**: BCrypt hashing (work factor 12)
- **SMTP passwords**: AES-256-CBC encryption
- **API tokens**: 32 random bytes → Base64, hashed for validation
- **Token display**: Shown ONCE on creation, never retrievable
- **JWT authentication**: 7-day expiry (configurable)
- **CORS**: Configurable allowed origins

## Database Schema

### Tables
- **Users**: User accounts with BCrypt passwords
- **ApiConnections**: API tokens with usage tracking
- **EmailAccounts**: SMTP/IMAP settings (encrypted passwords)
- **SyncedMessages**: Local cache of synced emails

## Configuration

### appsettings.json Options

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=emailbridge.db"
  },
  "Jwt": {
    "Secret": "your-secret-key",
    "Issuer": "EmailBridge",
    "Audience": "EmailBridgeUsers",
    "ExpiryDays": "7"
  },
  "Encryption": {
    "Key": "your-aes-256-key-32-bytes"
  },
  "EmailSync": {
    "IntervalMinutes": "5",
    "BatchSize": "50"
  },
  "Cors": {
    "AllowedOrigins": [ "http://localhost:5173" ]
  }
}
```

## Production Deployment

### Pre-Deployment Checklist
1. Generate strong JWT secret (32+ characters)
2. Generate AES-256 encryption key (32 bytes)
3. Configure HTTPS with SSL certificate
4. Update CORS allowed origins to HTTPS URLs
5. Set up automated database backups
6. Configure application monitoring
7. Implement rate limiting on external API

### Environment Variables (Alternative to appsettings.json)
```bash
export Jwt__Secret="your-production-jwt-secret"
export Encryption__Key="your-production-encryption-key"
export ConnectionStrings__DefaultConnection="Data Source=/var/emailbridge/emailbridge.db"
```

## API Documentation

See [API.md](API.md) for complete endpoint documentation with examples.

## Technology Stack

- **Backend**: ASP.NET Core 9.0
- **Database**: SQLite + Entity Framework Core 9.0
- **Email**: MailKit 4.15.1 (SMTP + IMAP)
- **Authentication**: JWT Bearer + BCrypt
- **Encryption**: AES-256-CBC
- **Frontend**: React + Vite + TypeScript (coming soon)

## Project Structure

```
EmailBridge/
├── EmailBridge.Core/         # Domain entities, DTOs, interfaces
│   ├── Entities/
│   ├── DTOs/
│   └── Interfaces/
├── EmailBridge.Infrastructure/  # EF Core, MailKit services
│   ├── Data/
│   └── Services/
├── EmailBridge.API/          # ASP.NET Core Web API
│   └── Controllers/
└── EmailBridge.UI/           # React frontend (coming soon)
```

## License

MIT

## Support

For issues or questions, please create an issue in the repository.
