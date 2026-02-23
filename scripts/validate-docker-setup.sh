#!/bin/bash
# Docker Setup Validation Script (Linux/Mac)
# Run this script to validate your Docker configuration

echo "=== Quit Smoking Application - Docker Setup Validation ==="
echo ""

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
NC='\033[0m' # No Color

# Check Docker installation
echo -e "${YELLOW}1. Checking Docker installation...${NC}"
if command -v docker &> /dev/null; then
    DOCKER_VERSION=$(docker --version)
    echo -e "${GREEN}   ✓ Docker is installed: $DOCKER_VERSION${NC}"
else
    echo -e "${RED}   ✗ Docker is not installed${NC}"
    echo -e "${RED}   Please install Docker: https://docs.docker.com/get-docker/${NC}"
    exit 1
fi

# Check Docker Compose
echo -e "${YELLOW}2. Checking Docker Compose...${NC}"
if docker compose version &> /dev/null; then
    COMPOSE_VERSION=$(docker compose version)
    echo -e "${GREEN}   ✓ Docker Compose is available: $COMPOSE_VERSION${NC}"
else
    echo -e "${RED}   ✗ Docker Compose is not available${NC}"
    exit 1
fi

# Check if Docker is running
echo -e "${YELLOW}3. Checking if Docker daemon is running...${NC}"
if docker ps &> /dev/null; then
    echo -e "${GREEN}   ✓ Docker daemon is running${NC}"
else
    echo -e "${RED}   ✗ Docker daemon is not running${NC}"
    echo -e "${RED}   Please start Docker${NC}"
    exit 1
fi

# Check required files
echo -e "${YELLOW}4. Checking required files...${NC}"
REQUIRED_FILES=(
    "docker-compose.yml"
    ".env.example"
    "src/backend/Dockerfile"
    "src/frontend/Dockerfile"
    "src/frontend/nginx.conf"
)

ALL_FILES_EXIST=true
for file in "${REQUIRED_FILES[@]}"; do
    if [ -f "$file" ]; then
        echo -e "${GREEN}   ✓ Found: $file${NC}"
    else
        echo -e "${RED}   ✗ Missing: $file${NC}"
        ALL_FILES_EXIST=false
    fi
done

if [ "$ALL_FILES_EXIST" = false ]; then
    echo -e "${RED}   Some required files are missing!${NC}"
    exit 1
fi

# Check .env file
echo -e "${YELLOW}5. Checking environment configuration...${NC}"
if [ -f ".env" ]; then
    echo -e "${GREEN}   ✓ .env file exists${NC}"
    
    # Check for required variables
    REQUIRED_VARS=("POSTGRES_PASSWORD" "JWT_SECRET")
    for var in "${REQUIRED_VARS[@]}"; do
        if grep -q "^$var=" .env; then
            VALUE=$(grep "^$var=" .env | cut -d'=' -f2)
            if [ ! -z "$VALUE" ] && [ "$VALUE" != "your_secure_postgres_password_here" ] && [ "$VALUE" != "your-super-secret-jwt-key-at-least-32-characters-long" ]; then
                echo -e "${GREEN}   ✓ $var is configured${NC}"
            else
                echo -e "${YELLOW}   ⚠ $var is set to default value - please update it!${NC}"
            fi
        else
            echo -e "${RED}   ✗ $var is not configured${NC}"
        fi
    done
else
    echo -e "${YELLOW}   ⚠ .env file not found${NC}"
    echo -e "${YELLOW}   Creating .env from .env.example...${NC}"
    cp .env.example .env
    echo -e "${GREEN}   ✓ .env file created${NC}"
    echo -e "${YELLOW}   ⚠ Please edit .env and update the passwords and secrets!${NC}"
fi

# Check port availability
echo -e "${YELLOW}6. Checking port availability...${NC}"
REQUIRED_PORTS=(5432 8080 8081)
PORTS_OK=true

for port in "${REQUIRED_PORTS[@]}"; do
    if lsof -Pi :$port -sTCP:LISTEN -t >/dev/null 2>&1 || netstat -tuln 2>/dev/null | grep -q ":$port "; then
        echo -e "${YELLOW}   ⚠ Port $port is already in use${NC}"
        PORTS_OK=false
    else
        echo -e "${GREEN}   ✓ Port $port is available${NC}"
    fi
done

if [ "$PORTS_OK" = false ]; then
    echo -e "${YELLOW}   Note: Some ports are in use. You may need to stop existing services or modify docker-compose.yml${NC}"
fi

# Validate Dockerfile syntax (basic check)
echo -e "${YELLOW}7. Validating Dockerfile syntax...${NC}"
DOCKERFILES=("src/backend/Dockerfile" "src/frontend/Dockerfile")
for dockerfile in "${DOCKERFILES[@]}"; do
    if grep -q "FROM" "$dockerfile" && grep -q "WORKDIR" "$dockerfile"; then
        echo -e "${GREEN}   ✓ $dockerfile appears valid${NC}"
    else
        echo -e "${RED}   ✗ $dockerfile may have issues${NC}"
    fi
done

# Summary
echo ""
echo -e "${CYAN}=== Validation Summary ===${NC}"
echo -e "${GREEN}Docker setup validation completed!${NC}"
echo ""
echo -e "${YELLOW}Next steps:${NC}"
echo "1. Review and update .env file with secure passwords"
echo "2. Run: docker-compose up -d"
echo "3. Wait for services to start (check with: docker-compose ps)"
echo "4. Access application:"
echo -e "   - Frontend: ${CYAN}http://localhost:8081${NC}"
echo -e "   - Backend: ${CYAN}http://localhost:8080${NC}"
echo "5. View logs: docker-compose logs -f"
echo ""
echo -e "${YELLOW}For detailed instructions, see: docs/DOCKER-DEPLOYMENT.md${NC}"
