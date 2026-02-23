# ── Build stage ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution + project files first so Docker can cache the restore layer.
COPY QuitSmoking.sln .
COPY src/backend/QuitSmoking.Api/QuitSmoking.Api.csproj                   src/backend/QuitSmoking.Api/
COPY src/backend/QuitSmoking.Application/QuitSmoking.Application.csproj   src/backend/QuitSmoking.Application/
COPY src/backend/QuitSmoking.Domain/QuitSmoking.Domain.csproj             src/backend/QuitSmoking.Domain/
COPY src/backend/QuitSmoking.Contracts/QuitSmoking.Contracts.csproj       src/backend/QuitSmoking.Contracts/
COPY src/backend/QuitSmoking.Infrastructure/QuitSmoking.Infrastructure.csproj src/backend/QuitSmoking.Infrastructure/

RUN dotnet restore src/backend/QuitSmoking.Api/QuitSmoking.Api.csproj

# Copy the rest and publish.
COPY . .
RUN dotnet publish src/backend/QuitSmoking.Api/QuitSmoking.Api.csproj \
    -c Release              \
    --no-restore            \
    -o /app/publish

# ── Runtime stage ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Create a non-root user for security.
RUN adduser --disabled-password --gecos "" appuser
USER appuser

COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "QuitSmoking.Api.dll"]
