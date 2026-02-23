# Docker Setup Validation Script
# Run this script to validate your Docker configuration

Write-Host "=== Quit Smoking Application - Docker Setup Validation ===" -ForegroundColor Cyan
Write-Host ""

# Check Docker installation
Write-Host "1. Checking Docker installation..." -ForegroundColor Yellow
try {
    $dockerVersion = docker --version
    Write-Host "   ✓ Docker is installed: $dockerVersion" -ForegroundColor Green
} catch {
    Write-Host "   ✗ Docker is not installed or not in PATH" -ForegroundColor Red
    Write-Host "   Please install Docker Desktop: https://www.docker.com/products/docker-desktop" -ForegroundColor Red
    exit 1
}

# Check Docker Compose
Write-Host "2. Checking Docker Compose..." -ForegroundColor Yellow
try {
    $composeVersion = docker compose version
    Write-Host "   ✓ Docker Compose is available: $composeVersion" -ForegroundColor Green
} catch {
    Write-Host "   ✗ Docker Compose is not available" -ForegroundColor Red
    exit 1
}

# Check if Docker is running
Write-Host "3. Checking if Docker daemon is running..." -ForegroundColor Yellow
try {
    docker ps | Out-Null
    Write-Host "   ✓ Docker daemon is running" -ForegroundColor Green
} catch {
    Write-Host "   ✗ Docker daemon is not running" -ForegroundColor Red
    Write-Host "   Please start Docker Desktop" -ForegroundColor Red
    exit 1
}

# Check required files
Write-Host "4. Checking required files..." -ForegroundColor Yellow
$requiredFiles = @(
    "docker-compose.yml",
    ".env.example",
    "src\backend\Dockerfile",
    "src\frontend\Dockerfile",
    "src\frontend\nginx.conf"
)

$allFilesExist = $true
foreach ($file in $requiredFiles) {
    if (Test-Path $file) {
        Write-Host "   ✓ Found: $file" -ForegroundColor Green
    } else {
        Write-Host "   ✗ Missing: $file" -ForegroundColor Red
        $allFilesExist = $false
    }
}

if (-not $allFilesExist) {
    Write-Host "   Some required files are missing!" -ForegroundColor Red
    exit 1
}

# Check .env file
Write-Host "5. Checking environment configuration..." -ForegroundColor Yellow
if (Test-Path ".env") {
    Write-Host "   ✓ .env file exists" -ForegroundColor Green
    
    # Read .env and check for required variables
    $envContent = Get-Content ".env" -Raw
    $requiredVars = @("POSTGRES_PASSWORD", "JWT_SECRET")
    
    foreach ($var in $requiredVars) {
        if ($envContent -match "$var=") {
            $value = ($envContent | Select-String "$var=(.+)" | ForEach-Object { $_.Matches.Groups[1].Value }).Trim()
            if ($value -and $value -ne "your_secure_postgres_password_here" -and $value -ne "your-super-secret-jwt-key-at-least-32-characters-long") {
                Write-Host "   ✓ $var is configured" -ForegroundColor Green
            } else {
                Write-Host "   ⚠ $var is set to default value - please update it!" -ForegroundColor Yellow
            }
        } else {
            Write-Host "   ✗ $var is not configured" -ForegroundColor Red
        }
    }
} else {
    Write-Host "   ⚠ .env file not found" -ForegroundColor Yellow
    Write-Host "   Creating .env from .env.example..." -ForegroundColor Yellow
    Copy-Item ".env.example" ".env"
    Write-Host "   ✓ .env file created" -ForegroundColor Green
    Write-Host "   ⚠ Please edit .env and update the passwords and secrets!" -ForegroundColor Yellow
}

# Check port availability
Write-Host "6. Checking port availability..." -ForegroundColor Yellow
$requiredPorts = @(5432, 8080, 8081)
$portsOk = $true

foreach ($port in $requiredPorts) {
    $connection = Test-NetConnection -ComputerName localhost -Port $port -InformationLevel Quiet -WarningAction SilentlyContinue
    if ($connection) {
        Write-Host "   ⚠ Port $port is already in use" -ForegroundColor Yellow
        $portsOk = $false
    } else {
        Write-Host "   ✓ Port $port is available" -ForegroundColor Green
    }
}

if (-not $portsOk) {
    Write-Host "   Note: Some ports are in use. You may need to stop existing services or modify docker-compose.yml" -ForegroundColor Yellow
}

# Validate Dockerfile syntax (basic check)
Write-Host "7. Validating Dockerfile syntax..." -ForegroundColor Yellow
$dockerfiles = @("src\backend\Dockerfile", "src\frontend\Dockerfile")
foreach ($dockerfile in $dockerfiles) {
    $content = Get-Content $dockerfile -Raw
    if ($content -match "FROM" -and $content -match "WORKDIR") {
        Write-Host "   ✓ $dockerfile appears valid" -ForegroundColor Green
    } else {
        Write-Host "   ✗ $dockerfile may have issues" -ForegroundColor Red
    }
}

# Summary
Write-Host ""
Write-Host "=== Validation Summary ===" -ForegroundColor Cyan
Write-Host "Docker setup validation completed!" -ForegroundColor Green
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "1. Review and update .env file with secure passwords" -ForegroundColor White
Write-Host "2. Run: docker-compose up -d" -ForegroundColor White
Write-Host "3. Wait for services to start (check with: docker-compose ps)" -ForegroundColor White
Write-Host "4. Access application:" -ForegroundColor White
Write-Host "   - Frontend: http://localhost:8081" -ForegroundColor Cyan
Write-Host "   - Backend: http://localhost:8080" -ForegroundColor Cyan
Write-Host "5. View logs: docker-compose logs -f" -ForegroundColor White
Write-Host ""
Write-Host "For detailed instructions, see: docs\DOCKER-DEPLOYMENT.md" -ForegroundColor Yellow
