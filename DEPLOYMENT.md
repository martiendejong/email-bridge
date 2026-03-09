# Email Bridge Deployment Guide

## Development Environment

### Prerequisites
- .NET 9.0 SDK
- Node.js 18+ (for frontend when implemented)
- SQLite (included with .NET)

### Backend Setup (Complete)

1. **Configure Environment**

Update `EmailBridge.API/appsettings.json` with proper secrets:

```json
{
  "Jwt": {
    "Secret": "CHANGE-THIS-super-secret-jwt-key-minimum-32-characters-required-for-security"
  },
  "Encryption": {
    "Key": "CHANGE-THIS-aes-256-key-32-ch"
  }
}
```

**⚠️ CRITICAL:** Both keys MUST be at least 32 characters!

2. **Run Backend**

```bash
cd EmailBridge.API
dotnet run
```

The API will:
- Apply database migrations automatically
- Create `emailbridge.db` in the API directory
- Start background email sync worker
- Listen on http://localhost:5001

3. **Test Backend**

```bash
# Make script executable
chmod +x test-api.sh

# Run tests
./test-api.sh
```

### Frontend Setup (Pending Implementation)

The frontend React app will be created in `EmailBridge.UI/` and will:
- Run on http://localhost:5173
- Proxy API calls to http://localhost:5001
- Provide user interface for email configuration and token management

**For now, use the API directly via curl, Postman, or integrate into your application.**

---

## Production Deployment

### Option 1: Docker (Recommended)

**1. Create Dockerfile**

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["EmailBridge.API/EmailBridge.API.csproj", "EmailBridge.API/"]
COPY ["EmailBridge.Core/EmailBridge.Core.csproj", "EmailBridge.Core/"]
COPY ["EmailBridge.Infrastructure/EmailBridge.Infrastructure.csproj", "EmailBridge.Infrastructure/"]
RUN dotnet restore "EmailBridge.API/EmailBridge.API.csproj"
COPY . .
WORKDIR "/src/EmailBridge.API"
RUN dotnet build "EmailBridge.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "EmailBridge.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "EmailBridge.API.dll"]
```

**2. Create docker-compose.yml**

```yaml
version: '3.8'

services:
  emailbridge:
    build: .
    ports:
      - "5001:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__DefaultConnection=Data Source=/data/emailbridge.db
      - Jwt__Secret=${JWT_SECRET}
      - Encryption__Key=${ENCRYPTION_KEY}
      - Cors__AllowedOrigins__0=${FRONTEND_URL}
    volumes:
      - emailbridge-data:/data
    restart: unless-stopped

volumes:
  emailbridge-data:
```

**3. Create .env file**

```bash
JWT_SECRET=your-production-jwt-secret-minimum-32-characters-required
ENCRYPTION_KEY=your-production-encryption-key-32
FRONTEND_URL=https://yourfrontend.com
```

**4. Deploy**

```bash
docker-compose up -d
```

---

### Option 2: IIS (Windows Server)

**1. Install Prerequisites**
- IIS with .NET 9.0 Hosting Bundle
- URL Rewrite Module
- ARR (Application Request Routing) for reverse proxy

**2. Publish Application**

```bash
dotnet publish EmailBridge.API/EmailBridge.API.csproj -c Release -o C:\inetpub\emailbridge
```

**3. Configure Environment Variables**

Set in IIS Application Settings:
- `Jwt:Secret` = production JWT secret
- `Encryption:Key` = production encryption key
- `ASPNETCORE_ENVIRONMENT` = Production

**4. Create IIS Site**
- Application Pool: No Managed Code (.NET Core)
- Binding: https://api.yourdomain.com:443
- SSL Certificate: Install valid certificate

**5. web.config**

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <system.webServer>
    <handlers>
      <add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" />
    </handlers>
    <aspNetCore processPath="dotnet"
                arguments=".\EmailBridge.API.dll"
                stdoutLogEnabled="false"
                stdoutLogFile=".\logs\stdout"
                hostingModel="inprocess" />
  </system.webServer>
</configuration>
```

---

### Option 3: Linux (Ubuntu/Debian)

**1. Install .NET 9.0 Runtime**

```bash
wget https://dot.net/v1/dotnet-install.sh
chmod +x dotnet-install.sh
./dotnet-install.sh --channel 9.0 --runtime aspnetcore
```

**2. Create Service User**

```bash
sudo useradd -r -s /bin/false emailbridge
```

**3. Publish Application**

```bash
dotnet publish EmailBridge.API/EmailBridge.API.csproj -c Release -o /var/www/emailbridge
sudo chown -R emailbridge:emailbridge /var/www/emailbridge
```

**4. Create systemd Service**

Create `/etc/systemd/system/emailbridge.service`:

```ini
[Unit]
Description=Email Bridge API
After=network.target

[Service]
Type=notify
User=emailbridge
WorkingDirectory=/var/www/emailbridge
ExecStart=/usr/bin/dotnet /var/www/emailbridge/EmailBridge.API.dll
Restart=always
RestartSec=10
KillSignal=SIGINT
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=Jwt__Secret=your-production-jwt-secret-here
Environment=Encryption__Key=your-production-encryption-key
Environment=ConnectionStrings__DefaultConnection=Data Source=/var/emailbridge/emailbridge.db

[Install]
WantedBy=multi-user.target
```

**5. Enable and Start Service**

```bash
sudo systemctl enable emailbridge
sudo systemctl start emailbridge
sudo systemctl status emailbridge
```

**6. Configure Nginx Reverse Proxy**

Create `/etc/nginx/sites-available/emailbridge`:

```nginx
server {
    listen 80;
    server_name api.yourdomain.com;
    return 301 https://$server_name$request_uri;
}

server {
    listen 443 ssl http2;
    server_name api.yourdomain.com;

    ssl_certificate /etc/letsencrypt/live/api.yourdomain.com/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/api.yourdomain.com/privkey.pem;

    location / {
        proxy_pass http://localhost:5001;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection keep-alive;
        proxy_set_header Host $host;
        proxy_cache_bypass $http_upgrade;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
}
```

Enable site:

```bash
sudo ln -s /etc/nginx/sites-available/emailbridge /etc/nginx/sites-enabled/
sudo nginx -t
sudo systemctl restart nginx
```

---

## SSL Certificate (Production Required)

### Let's Encrypt (Free)

```bash
sudo apt-get install certbot python3-certbot-nginx
sudo certbot --nginx -d api.yourdomain.com
```

### Manual Certificate

1. Obtain certificate from your provider
2. Install in IIS or copy to server
3. Update nginx/IIS configuration with certificate paths

---

## Database Management

### Backup

```bash
# SQLite backup
sqlite3 emailbridge.db ".backup emailbridge-backup-$(date +%Y%m%d).db"

# Automated daily backup (crontab)
0 2 * * * sqlite3 /var/emailbridge/emailbridge.db ".backup /var/backups/emailbridge-$(date +\%Y\%m\%d).db"
```

### Restore

```bash
# Stop service
sudo systemctl stop emailbridge

# Restore database
cp emailbridge-backup-20260309.db /var/emailbridge/emailbridge.db

# Start service
sudo systemctl start emailbridge
```

### Migration

When updating application:

```bash
# Pull new version
cd /var/www/emailbridge
dotnet ef database update --project EmailBridge.Infrastructure

# Restart service
sudo systemctl restart emailbridge
```

---

## Monitoring

### Application Logs

```bash
# systemd logs (Linux)
sudo journalctl -u emailbridge -f

# IIS logs (Windows)
C:\inetpub\emailbridge\logs\stdout*

# Docker logs
docker-compose logs -f emailbridge
```

### Health Check Endpoint

Add to Program.cs:

```csharp
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));
```

Test:

```bash
curl http://localhost:5001/health
```

### Monitoring with Prometheus (Optional)

1. Install `prometheus-net.AspNetCore` package
2. Add to Program.cs:
```csharp
app.UseHttpMetrics();
app.MapMetrics();
```

---

## Security Checklist

- [ ] Change default JWT secret (32+ characters)
- [ ] Change default encryption key (32 characters)
- [ ] Enable HTTPS in production
- [ ] Configure CORS to only allow your frontend domain
- [ ] Set up firewall rules (allow only 443/80)
- [ ] Implement rate limiting on external API
- [ ] Regular database backups (daily minimum)
- [ ] Keep .NET runtime updated
- [ ] Review logs regularly for suspicious activity
- [ ] Use strong passwords for email accounts
- [ ] Consider 2FA for user accounts (future enhancement)
- [ ] Rotate API tokens periodically

---

## Performance Tuning

### Database Optimization

```sql
-- Create indexes for faster queries
CREATE INDEX idx_syncedmessages_accountid ON SyncedMessages(EmailAccountId);
CREATE INDEX idx_syncedmessages_externalid ON SyncedMessages(ExternalMessageId);
CREATE INDEX idx_apiconnections_tokenhash ON ApiConnections(TokenHash);
```

### Background Sync Tuning

Adjust in appsettings.json:

```json
{
  "EmailSync": {
    "IntervalMinutes": "5",  // Increase to reduce server load
    "BatchSize": "50"         // Adjust based on email volume
  }
}
```

### Connection Pooling

ASP.NET Core handles connection pooling automatically. For high-traffic scenarios, consider:

```csharp
// Program.cs
builder.Services.AddDbContext<EmailBridgeDbContext>(options =>
    options.UseSqlite(connectionString, sqliteOptions =>
    {
        sqliteOptions.CommandTimeout(30);
    }));
```

---

## Troubleshooting

### Issue: "Encryption key must be at least 32 characters"

**Solution:** Update appsettings.json with a 32-character encryption key:

```json
{
  "Encryption": {
    "Key": "CHANGE-THIS-aes-256-key-32-ch"
  }
}
```

### Issue: CORS errors from frontend

**Solution:** Add frontend URL to CORS configuration:

```json
{
  "Cors": {
    "AllowedOrigins": [ "https://yourfrontend.com" ]
  }
}
```

### Issue: Background worker not syncing

**Check:**
1. Email credentials are correct
2. IMAP/SMTP servers are reachable
3. Check application logs for errors
4. Verify email account is marked as `IsActive = true`

### Issue: SQLite database locked

**Solution:**
- Ensure only one application instance is running
- Check for orphaned processes
- Restart application

### Issue: API tokens not working

**Verify:**
1. Token is being sent in `X-Api-Token` header
2. Email is being sent in `X-Email` header
3. Email matches configured account
4. Token hasn't been revoked
5. Check token hash in database matches

---

## Upgrading

### From Development to Production

1. Update appsettings.Production.json with production secrets
2. Publish in Release configuration
3. Apply database migrations
4. Test all endpoints in production environment
5. Monitor logs for first 24 hours

### Future Version Updates

1. Backup database
2. Stop application
3. Deploy new version
4. Run migrations: `dotnet ef database update`
5. Start application
6. Verify health endpoint
7. Test critical paths

---

## Support & Maintenance

### Regular Tasks

**Daily:**
- Check application logs for errors
- Monitor disk space (database growth)

**Weekly:**
- Review API token usage
- Check for suspicious activity
- Verify background sync is working

**Monthly:**
- Update .NET runtime if security patches available
- Review and rotate inactive API tokens
- Database optimization (VACUUM)

```bash
# SQLite VACUUM (reduces database size)
sqlite3 emailbridge.db "VACUUM;"
```

**Quarterly:**
- Rotate JWT secret and Encryption key
- Full security audit
- Performance review and optimization

---

## Additional Resources

- [ASP.NET Core Documentation](https://docs.microsoft.com/aspnet/core)
- [MailKit Documentation](https://github.com/jstedfast/MailKit)
- [Entity Framework Core](https://docs.microsoft.com/ef/core)
- [SQLite Documentation](https://www.sqlite.org/docs.html)

For questions or issues, refer to README.md or create an issue in the repository.
