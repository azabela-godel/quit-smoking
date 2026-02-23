# Docker Deployment Guide

This guide explains how to deploy the Quit Smoking application using Docker and Docker Compose.

## Prerequisites

- Docker 20.10 or later
- Docker Compose 2.0 or later

## Quick Start

1. **Clone the repository and navigate to the project root**

2. **Create environment file**
   ```bash
   cp .env.example .env
   ```
   
   Edit `.env` and update the following values:
   - `POSTGRES_PASSWORD`: Strong password for PostgreSQL
   - `JWT_SECRET`: At least 32 characters long random string

3. **Build and start all services**
   ```bash
   docker-compose up -d
   ```

4. **Access the application**
   - Frontend: http://localhost:8081
   - Backend API: http://localhost:8080
   - Database: localhost:5432

5. **View logs**
   ```bash
   # All services
   docker-compose logs -f
   
   # Specific service
   docker-compose logs -f backend
   docker-compose logs -f frontend
   docker-compose logs -f db
   ```

6. **Stop services**
   ```bash
   docker-compose down
   ```

7. **Stop and remove volumes (WARNING: This deletes all data)**
   ```bash
   docker-compose down -v
   ```

## Architecture

### Services

1. **Database (db)**
   - Image: `postgres:16-alpine`
   - Port: 5432
   - Volume: `postgres_data` for data persistence

2. **Backend API (backend)**
   - Built from: `src/backend/Dockerfile`
   - Base Image: `mcr.microsoft.com/dotnet/aspnet:9.0-alpine`
   - Port: 8080
   - Health check: `/health` endpoint

3. **Frontend (frontend)**
   - Built from: `src/frontend/Dockerfile`
   - Base Image: `nginx:alpine`
   - Port: 8081 (mapped to internal 8080)
   - Serves Blazor WebAssembly static files

### Network

All services communicate through the `quit-smoking-network` bridge network.

## Docker Best Practices Implemented

### Security
- ✅ **Non-root users**: Both backend and frontend run as non-root users
- ✅ **Alpine base images**: Minimal attack surface with Alpine Linux
- ✅ **Security headers**: Nginx configured with security headers (X-Frame-Options, X-Content-Type-Options, etc.)
- ✅ **Secrets management**: Sensitive data via environment variables

### Performance
- ✅ **Multi-stage builds**: Separate build and runtime stages reduce image size
- ✅ **Layer caching**: Dependencies restored before copying source code
- ✅ **Gzip compression**: Nginx configured with gzip for static assets
- ✅ **Asset caching**: Proper cache headers for static files

### Reliability
- ✅ **Health checks**: All services have health checks configured
- ✅ **Restart policies**: Automatic restart on failure
- ✅ **Dependency management**: Services start in correct order with health checks
- ✅ **Resource limits**: Container resource constraints (can be added to docker-compose.yml)

### Observability
- ✅ **Structured logging**: HTTP request logging in backend
- ✅ **Access logs**: Nginx access and error logs
- ✅ **Health endpoints**: Monitoring-friendly health checks

## Image Sizes

Expected sizes (approximate):
- Backend: ~110 MB (Alpine-based)
- Frontend: ~45 MB (nginx:alpine + static files)
- Database: ~250 MB (postgres:16-alpine)

Compare this to non-Alpine images which would be 2-3x larger.

## Development vs Production

### Development Mode

```bash
# Copy development environment
cp .env.example .env

# Set development environment
# Edit .env: ASPNETCORE_ENVIRONMENT=Development

docker-compose up -d
```

### Production Mode

1. **Update environment variables** in `.env`:
   - Strong `POSTGRES_PASSWORD`
   - Secure `JWT_SECRET` (at least 32 characters)
   - Set `ASPNETCORE_ENVIRONMENT=Production`

2. **Consider adding resource limits** in `docker-compose.yml`:
   ```yaml
   backend:
     deploy:
       resources:
         limits:
           cpus: '1'
           memory: 512M
         reservations:
           cpus: '0.5'
           memory: 256M
   ```

3. **Use Docker secrets** instead of environment variables for sensitive data (Docker Swarm)

4. **Set up reverse proxy** (Traefik, Nginx) for SSL termination

5. **Configure backups** for PostgreSQL volume

## Maintenance

### Update Images

```bash
# Pull latest base images
docker-compose pull

# Rebuild with latest dependencies
docker-compose build --no-cache

# Restart services
docker-compose up -d
```

### Backup Database

```bash
# Create backup
docker exec quit-smoking-db pg_dump -U postgres quit_smoking > backup_$(date +%Y%m%d_%H%M%S).sql

# Restore backup
docker exec -i quit-smoking-db psql -U postgres quit_smoking < backup_20260224_120000.sql
```

### View Resource Usage

```bash
# Container stats
docker stats

# Specific service
docker stats quit-smoking-backend
```

### Clean Up Unused Resources

```bash
# Remove unused images
docker image prune -a

# Remove unused volumes
docker volume prune

# Remove everything unused
docker system prune -a --volumes
```

## Troubleshooting

### Backend won't start

1. Check logs: `docker-compose logs backend`
2. Verify database connection: `docker-compose logs db`
3. Ensure environment variables are set correctly in `.env`
4. Check health: `curl http://localhost:8080/health`

### Frontend shows blank page

1. Check logs: `docker-compose logs frontend`
2. Check browser console for errors
3. Verify API connection in browser network tab
4. Ensure CORS settings allow frontend origin

### Database connection issues

1. Check if database is running: `docker-compose ps db`
2. Check database health: `docker exec quit-smoking-db pg_isready -U postgres`
3. Verify connection string in backend logs
4. Check network: `docker network inspect quit-smoking-network`

### Port conflicts

If ports 8080, 8081, or 5432 are already in use:

Edit `docker-compose.yml` and change the host ports (left side):
```yaml
ports:
  - "8082:8080"  # Changed from 8080:8080
```

## Monitoring

### Health Check Endpoints

- Backend: http://localhost:8080/health
- Frontend: http://localhost:8081/health

### Check Service Health

```bash
# All services
docker-compose ps

# Specific service health
docker inspect --format='{{.State.Health.Status}}' quit-smoking-backend
```

### Logs

```bash
# Follow all logs
docker-compose logs -f

# Filter by service and time
docker-compose logs --tail=100 backend

# Search logs
docker-compose logs backend | grep ERROR
```

## Advanced Configuration

### Custom Nginx Configuration

Edit `src/frontend/nginx.conf` to customize:
- Cache durations
- Security headers
- API proxy configuration
- Rate limiting

### Database Tuning

Add to `docker-compose.yml` under `db` service:
```yaml
command:
  - "postgres"
  - "-c"
  - "max_connections=200"
  - "-c"
  - "shared_buffers=256MB"
```

### SSL/TLS Support

For production, use a reverse proxy (Traefik, Nginx, Caddy) in front of your services:

```yaml
# Example Traefik labels
labels:
  - "traefik.enable=true"
  - "traefik.http.routers.frontend.rule=Host(`quit-smoking.example.com`)"
  - "traefik.http.routers.frontend.tls=true"
  - "traefik.http.routers.frontend.tls.certresolver=letsencrypt"
```

## Security Checklist

- [ ] Changed default `POSTGRES_PASSWORD` in `.env`
- [ ] Generated secure `JWT_SECRET` (32+ characters)
- [ ] Configured firewall rules for exposed ports
- [ ] Set up SSL/TLS certificate
- [ ] Configured database backups
- [ ] Reviewed and updated CORS origins
- [ ] Enabled Docker content trust (optional)
- [ ] Set up log aggregation (optional)
- [ ] Configured monitoring/alerting (optional)

## Support

For issues related to:
- Application: Check application logs
- Docker: Check Docker/Docker Compose documentation
- PostgreSQL: Check PostgreSQL logs and documentation
