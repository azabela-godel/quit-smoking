# ── Build stage ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build

# Install required dependencies for .NET build on Alpine
RUN apk add --no-cache clang build-base zlib-dev

WORKDIR /src

# Copy solution + project file
COPY ../../QuitSmoking.sln ./
COPY QuitSmoking.Web/QuitSmoking.Web.csproj QuitSmoking.Web/

# Restore dependencies
RUN dotnet restore QuitSmoking.Web/QuitSmoking.Web.csproj

# Copy the rest of the source code
COPY QuitSmoking.Web/ QuitSmoking.Web/

# Build and publish the Blazor WebAssembly application
RUN dotnet publish QuitSmoking.Web/QuitSmoking.Web.csproj \
    -c Release \
    --no-restore \
    -o /app/publish

# ── Runtime stage ──────────────────────────────────────────────────────────
FROM nginx:alpine AS runtime

# Install additional tools for better container management
RUN apk add --no-cache \
    ca-certificates \
    tzdata

WORKDIR /usr/share/nginx/html

# Remove default nginx static assets
RUN rm -rf ./*

# Copy published Blazor WASM app from build stage
COPY --from=build /app/publish/wwwroot .

# Copy custom nginx configuration
COPY nginx.conf /etc/nginx/nginx.conf

# Create nginx user if it doesn't exist and set permissions
RUN chown -R nginx:nginx /usr/share/nginx/html \
    && chown -R nginx:nginx /var/cache/nginx \
    && chown -R nginx:nginx /var/log/nginx \
    && chown -R nginx:nginx /etc/nginx/conf.d \
    && touch /var/run/nginx.pid \
    && chown -R nginx:nginx /var/run/nginx.pid

# Switch to non-root user
USER nginx

# Expose port
EXPOSE 8080

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
    CMD wget --no-verbose --tries=1 --spider http://localhost:8080 || exit 1

# Start nginx
CMD ["nginx", "-g", "daemon off;"]
