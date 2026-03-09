# Email Bridge - Quick Start Guide

Get up and running with Email Bridge in 5 minutes.

## Step 1: Start the Backend

```bash
cd EmailBridge.API
dotnet run
```

The API will start on **http://localhost:5001**

## Step 2: Register a User

```bash
curl -X POST http://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"your@email.com","password":"YourPassword123"}'
```

Save the returned JWT token!

## Step 3: Configure Email Settings

Replace `<JWT_TOKEN>` with your token from Step 2:

```bash
curl -X PUT http://localhost:5001/api/settings/email \
  -H "Authorization: Bearer <JWT_TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{
    "smtpServer": "smtp.gmail.com",
    "smtpPort": 587,
    "smtpUsername": "your@gmail.com",
    "smtpPassword": "your-app-password",
    "imapServer": "imap.gmail.com",
    "imapPort": 993,
    "fromEmail": "your@gmail.com",
    "fromName": "Your Name",
    "useSsl": true
  }'
```

**Gmail Users:** Use an [App Password](https://support.google.com/accounts/answer/185833), not your regular password!

## Step 4: Test Connection (Optional)

```bash
curl -X POST http://localhost:5001/api/settings/email/test \
  -H "Authorization: Bearer <JWT_TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{
    "smtpServer": "smtp.gmail.com",
    "smtpPort": 587,
    "smtpUsername": "your@gmail.com",
    "smtpPassword": "your-app-password",
    "imapServer": "imap.gmail.com",
    "imapPort": 993,
    "fromEmail": "your@gmail.com",
    "fromName": "Your Name",
    "useSsl": true
  }'
```

Should return:
```json
{
  "smtp": { "success": true, "message": "SMTP connection successful" },
  "imap": { "success": true, "message": "IMAP connection successful" }
}
```

## Step 5: Create API Token for External Use

```bash
curl -X POST http://localhost:5001/api/connections \
  -H "Authorization: Bearer <JWT_TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{"name":"My Application"}'
```

Save the returned `token` - **it's shown only once!**

## Step 6: Send Your First Email

Replace `<API_TOKEN>` and `<YOUR_EMAIL>`:

```bash
curl -X POST http://localhost:5001/api/external/send \
  -H "X-Api-Token: <API_TOKEN>" \
  -H "X-Email: your@gmail.com" \
  -H "Content-Type: application/json" \
  -d '{
    "to": "recipient@example.com",
    "subject": "Test from Email Bridge",
    "body": "<h1>Success!</h1><p>Email Bridge is working!</p>",
    "isHtml": true
  }'
```

## Step 7: Fetch Recent Messages

```bash
curl -X GET "http://localhost:5001/api/external/messages?limit=5" \
  -H "X-Api-Token: <API_TOKEN>" \
  -H "X-Email: your@gmail.com"
```

## What's Next?

### Integrate into Your Application

**Python Example:**

```python
import requests

API_TOKEN = "your-api-token-here"
API_EMAIL = "your@gmail.com"
BASE_URL = "http://localhost:5001/api/external"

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
        "subject": "Order Confirmation",
        "body": "<h1>Thank you!</h1>",
        "isHtml": True
    }
)

print(response.json())
```

**JavaScript/Node.js Example:**

```javascript
const axios = require('axios');

const API_TOKEN = 'your-api-token-here';
const API_EMAIL = 'your@gmail.com';
const BASE_URL = 'http://localhost:5001/api/external';

const headers = {
    'X-Api-Token': API_TOKEN,
    'X-Email': API_EMAIL,
    'Content-Type': 'application/json'
};

// Send email
axios.post(`${BASE_URL}/send`, {
    to: 'customer@example.com',
    subject: 'Order Confirmation',
    body: '<h1>Thank you!</h1>',
    isHtml: true
}, { headers })
.then(response => console.log(response.data))
.catch(error => console.error(error));
```

**C# Example:**

```csharp
using System.Net.Http;
using System.Text.Json;

var client = new HttpClient();
client.DefaultRequestHeaders.Add("X-Api-Token", "your-api-token-here");
client.DefaultRequestHeaders.Add("X-Email", "your@gmail.com");

var payload = new
{
    to = "customer@example.com",
    subject = "Order Confirmation",
    body = "<h1>Thank you!</h1>",
    isHtml = true
};

var response = await client.PostAsJsonAsync(
    "http://localhost:5001/api/external/send",
    payload
);

var result = await response.Content.ReadAsStringAsync();
Console.WriteLine(result);
```

### Explore More Features

- **Search emails:** Add `?search=invoice` to messages endpoint
- **Move messages:** POST to `/api/external/move`
- **Delete messages:** POST to `/api/external/delete`
- **Create folders:** POST to `/api/external/create-folder`
- **Manual sync:** GET `/api/external/sync`

### Full Documentation

- [Complete API Reference](API.md)
- [Deployment Guide](DEPLOYMENT.md)
- [Main README](README.md)

## Troubleshooting

### "Encryption key must be at least 32 characters"

Edit `appsettings.json` and ensure:
```json
{
  "Encryption": {
    "Key": "CHANGE-THIS-aes-256-key-32-chars!"
  }
}
```

The key must be exactly 32 characters or more.

### Gmail: "Username and Password not accepted"

1. Enable 2-Step Verification in Gmail
2. Generate an [App Password](https://support.google.com/accounts/answer/185833)
3. Use the App Password instead of your regular password

### Outlook: Connection failed

Use these settings:
```json
{
  "smtpServer": "smtp.office365.com",
  "smtpPort": 587,
  "imapServer": "outlook.office365.com",
  "imapPort": 993,
  "useSsl": true
}
```

### CORS errors

Add your frontend URL to `appsettings.json`:
```json
{
  "Cors": {
    "AllowedOrigins": [ "http://localhost:3000", "https://yourapp.com" ]
  }
}
```

## Production Ready?

For production deployment:

1. Change JWT secret (32+ characters)
2. Change Encryption key (32 characters)
3. Enable HTTPS
4. Set up proper database backups
5. Configure monitoring

See [DEPLOYMENT.md](DEPLOYMENT.md) for full production deployment guide.

---

**Need Help?** Check out the [full API documentation](API.md) or create an issue in the repository.
