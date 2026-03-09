# Email Bridge API Documentation

Base URL: `http://localhost:5000/api`

## Authentication

### JWT Authentication (Frontend/User Routes)
Used for `/api/auth`, `/api/settings`, `/api/connections` endpoints.

Include JWT token in Authorization header:
```
Authorization: Bearer <jwt-token>
```

### Token Authentication (External API Routes)
Used for `/api/external/*` endpoints.

Include these headers:
```
X-Api-Token: <your-api-token>
X-Email: <configured-email@example.com>
```

---

## Auth Endpoints

### POST /api/auth/register
Register a new user account.

**Request Body:**
```json
{
  "email": "user@example.com",
  "password": "your-secure-password"
}
```

**Response:**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "email": "user@example.com",
  "expiry": "2026-03-16T12:00:00Z"
}
```

### POST /api/auth/login
Login with existing credentials.

**Request Body:**
```json
{
  "email": "user@example.com",
  "password": "your-secure-password"
}
```

**Response:** Same as register

---

## Settings Endpoints (Requires JWT Auth)

### GET /api/settings/email
Get current email configuration.

**Response:**
```json
{
  "smtpServer": "smtp.example.com",
  "smtpPort": 587,
  "smtpUsername": "user@example.com",
  "imapServer": "imap.example.com",
  "imapPort": 993,
  "fromEmail": "user@example.com",
  "fromName": "John Doe",
  "useSsl": true,
  "isConfigured": true
}
```

### PUT /api/settings/email
Update email configuration.

**Request Body:**
```json
{
  "smtpServer": "smtp.example.com",
  "smtpPort": 587,
  "smtpUsername": "user@example.com",
  "smtpPassword": "your-email-password",
  "imapServer": "imap.example.com",
  "imapPort": 993,
  "fromEmail": "user@example.com",
  "fromName": "John Doe",
  "useSsl": true
}
```

**Response:**
```json
{
  "message": "Email settings updated successfully"
}
```

### POST /api/settings/email/test
Test email connection before saving.

**Request Body:** Same as PUT /api/settings/email

**Response:**
```json
{
  "smtp": {
    "success": true,
    "message": "SMTP connection successful"
  },
  "imap": {
    "success": true,
    "message": "IMAP connection successful"
  }
}
```

### DELETE /api/settings/email
Remove email account (soft delete).

**Response:**
```json
{
  "message": "Email account removed"
}
```

---

## API Connections Endpoints (Requires JWT Auth)

### GET /api/connections
List all API tokens for current user.

**Response:**
```json
[
  {
    "id": 1,
    "name": "My CRM Integration",
    "createdAt": "2026-03-09T10:00:00Z",
    "lastUsedAt": "2026-03-09T14:30:00Z",
    "isActive": true,
    "token": null
  }
]
```

### POST /api/connections
Create a new API token.

**Request Body:**
```json
{
  "name": "My CRM Integration"
}
```

**Response:**
```json
{
  "id": 1,
  "name": "My CRM Integration",
  "createdAt": "2026-03-09T10:00:00Z",
  "lastUsedAt": null,
  "isActive": true,
  "token": "a1b2c3d4e5f6g7h8i9j0k1l2m3n4o5p6q7r8s9t0u1v2w3x4y5z6A7B8C9D0=="
}
```

**⚠️ CRITICAL:** Token is shown ONLY ONCE. Copy it immediately!

### DELETE /api/connections/{id}
Revoke an API token.

**Response:**
```json
{
  "message": "Connection revoked"
}
```

### PUT /api/connections/{id}
Rename an API token.

**Request Body:**
```json
{
  "name": "Updated Integration Name"
}
```

**Response:**
```json
{
  "message": "Connection renamed"
}
```

---

## External API Endpoints (Requires Token Auth)

All endpoints require headers:
```
X-Api-Token: your-token-here
X-Email: configured-email@example.com
```

### POST /api/external/send
Send an email.

**Request Body:**
```json
{
  "to": "recipient@example.com",
  "subject": "Test Email",
  "body": "<h1>Hello</h1><p>This is a test.</p>",
  "isHtml": true,
  "attachments": [
    {
      "filename": "document.pdf",
      "base64Content": "JVBERi0xLjQKJ..."
    }
  ]
}
```

**Response:**
```json
{
  "message": "Email sent successfully"
}
```

### GET /api/external/messages
Fetch messages from a folder.

**Query Parameters:**
- `folder` (optional): Folder name (default: "INBOX")
- `limit` (optional): Number of messages to fetch (default: 50)
- `offset` (optional): Skip N messages (default: 0)
- `search` (optional): Search term (searches subject, body, from)

**Example Request:**
```
GET /api/external/messages?folder=INBOX&limit=10&offset=0&search=invoice
```

**Response:**
```json
[
  {
    "id": "12345",
    "subject": "Invoice #1234",
    "from": "billing@example.com",
    "to": "user@example.com",
    "body": "Your invoice is attached...",
    "isRead": false,
    "hasAttachments": true,
    "folder": "INBOX",
    "timestamp": "2026-03-09T10:30:00Z",
    "attachments": null
  }
]
```

### GET /api/external/message/{id}
Get full message details with attachments.

**Response:**
```json
{
  "id": "12345",
  "subject": "Invoice #1234",
  "from": "billing@example.com",
  "to": "user@example.com",
  "body": "Your invoice is attached...",
  "isRead": false,
  "hasAttachments": true,
  "folder": "INBOX",
  "timestamp": "2026-03-09T10:30:00Z",
  "attachments": [
    {
      "filename": "invoice.pdf",
      "base64Content": "JVBERi0xLjQKJ..."
    }
  ]
}
```

### GET /api/external/folders
List all IMAP folders.

**Response:**
```json
[
  "INBOX",
  "Sent",
  "Drafts",
  "Trash",
  "Archive",
  "Work/Projects"
]
```

### POST /api/external/move
Move a message to another folder.

**Request Body:**
```json
{
  "messageId": "12345",
  "targetFolder": "Archive"
}
```

**Response:**
```json
{
  "message": "Message moved successfully"
}
```

### POST /api/external/delete
Delete a message.

**Request Body:**
```json
{
  "messageId": "12345",
  "permanent": false
}
```

- `permanent: false` → Moves to Trash
- `permanent: true` → Permanently deletes

**Response:**
```json
{
  "message": "Message deleted successfully"
}
```

### POST /api/external/mark-read
Mark a message as read or unread.

**Request Body:**
```json
{
  "messageId": "12345",
  "isRead": true
}
```

**Response:**
```json
{
  "message": "Message updated successfully"
}
```

### POST /api/external/create-folder
Create a new IMAP folder.

**Request Body:**
```json
{
  "folderName": "Work/NewProject"
}
```

**Response:**
```json
{
  "message": "Folder created successfully"
}
```

### GET /api/external/sync
Trigger manual email sync.

Fetches last 50 messages from INBOX and stores in local cache.

**Response:**
```json
{
  "message": "Synced 12 new messages"
}
```

---

## Error Responses

All endpoints return appropriate HTTP status codes:

- `200 OK` - Success
- `400 Bad Request` - Invalid input
- `401 Unauthorized` - Invalid/missing auth token
- `404 Not Found` - Resource not found
- `500 Internal Server Error` - Server error

**Error Response Format:**
```json
{
  "message": "Error description here"
}
```

---

## Rate Limiting

**Production Recommendation:**
Implement rate limiting on external API endpoints:
- 100 requests per minute per token
- 1000 requests per hour per token

---

## Common Email Provider Settings

### Gmail
```
SMTP Server: smtp.gmail.com
SMTP Port: 587
IMAP Server: imap.gmail.com
IMAP Port: 993
Use SSL: true
Note: Requires App Password (not regular password)
```

### Outlook/Office 365
```
SMTP Server: smtp.office365.com
SMTP Port: 587
IMAP Server: outlook.office365.com
IMAP Port: 993
Use SSL: true
```

### Vimexx (Example)
```
SMTP Server: smtp.vimexx.nl
SMTP Port: 587
IMAP Server: imap.vimexx.nl
IMAP Port: 993
Use SSL: true
```

---

## Webhook Integration Example (Python)

```python
import requests

API_TOKEN = "your-token-here"
API_EMAIL = "info@example.com"
BASE_URL = "http://localhost:5000/api/external"

headers = {
    "X-Api-Token": API_TOKEN,
    "X-Email": API_EMAIL,
    "Content-Type": "application/json"
}

# Send email
response = requests.post(
    f"{BASE_URL}/send",
    headers=headers,
    json={
        "to": "customer@example.com",
        "subject": "Your Order Confirmation",
        "body": "<h1>Thank you for your order!</h1>",
        "isHtml": True
    }
)

print(response.json())

# Fetch recent messages
response = requests.get(
    f"{BASE_URL}/messages?limit=10",
    headers=headers
)

messages = response.json()
for msg in messages:
    print(f"{msg['subject']} - {msg['from']}")
```

---

## Testing with curl

### Complete Workflow Example

```bash
# 1. Register user
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"test@example.com","password":"Test123!"}'

# 2. Login (get JWT token)
JWT=$(curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"test@example.com","password":"Test123!"}' | jq -r '.token')

# 3. Configure email settings
curl -X PUT http://localhost:5000/api/settings/email \
  -H "Authorization: Bearer $JWT" \
  -H "Content-Type: application/json" \
  -d '{
    "smtpServer":"smtp.example.com",
    "smtpPort":587,
    "smtpUsername":"test@example.com",
    "smtpPassword":"your-password",
    "imapServer":"imap.example.com",
    "imapPort":993,
    "fromEmail":"test@example.com",
    "fromName":"Test User",
    "useSsl":true
  }'

# 4. Create API token
TOKEN=$(curl -X POST http://localhost:5000/api/connections \
  -H "Authorization: Bearer $JWT" \
  -H "Content-Type: application/json" \
  -d '{"name":"My Integration"}' | jq -r '.token')

# 5. Send email via external API
curl -X POST http://localhost:5000/api/external/send \
  -H "X-Api-Token: $TOKEN" \
  -H "X-Email: test@example.com" \
  -H "Content-Type: application/json" \
  -d '{
    "to":"recipient@example.com",
    "subject":"Test",
    "body":"Hello from Email Bridge!",
    "isHtml":false
  }'
```

---

## Support

For questions or issues, please refer to the main README.md or create an issue in the repository.
