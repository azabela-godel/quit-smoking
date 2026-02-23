# ── Build stage ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build

# Install required dependencies for .NET build on Alpine
RUN apk add --no-cache clang build-base zlib-dev

WORKDIR /src

# Copy solution + project files first so Docker can cache the restore layer.
COPY ../../QuitSmoking.sln ./
COPY QuitSmoking.Api/QuitSmoking.Api.csproj                   QuitSmoking.Api/
COPY QuitSmoking.Application/QuitSmoking.Application.csproj   QuitSmoking.Application/
COPY QuitSmoking.Domain/QuitSmoking.Domain.csproj             QuitSmoking.Domain/
COPY QuitSmoking.Contracts/QuitSmoking.Contracts.csproj       QuitSmoking.Contracts/
COPY QuitSmoking.Infrastructure/QuitSmoking.Infrastructure.csproj QuitSmoking.Infrastructure/

# Restore dependencies
RUN dotnet restore QuitSmoking.Api/QuitSmoking.Api.csproj

# Copy the rest of the source code
COPY . .

# Build and publish the application
RUN dotnet publish QuitSmoking.Api/QuitSmoking.Api.csproj \
    -c Release \
    --no-restore \
    -o /app/publish \
    /p:UseAppHost=false

# ── Runtime stage ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS runtime

# Install required runtime dependencies
RUN apk add --no-cache \
    ca-certificates \
    tzdata \
    && update-ca-certificates

WORKDIR /app

# Create a non-root user for security
RUN addgroup -g 1000 appuser \
    && adduser -D -u 1000 -G appuser appuser \
    && chown -R appuser:appuser /app

# Copy published application from build stage
COPY --from=build --chown=appuser:appuser /app/publish .

# Switch to non-root user
USER appuser

# Expose port
EXPOSE 8080

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    DOTNET_RUNNING_IN_CONTAINER=true

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
    CMD wget --no-verbose --tries=1 --spider http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "QuitSmoking.Api.dll"]
