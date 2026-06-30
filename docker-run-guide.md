# Huong Dan Build va Chay Docker Services

## 1. Yeu Cau

- Docker Desktop da duoc cai dat va dang chay
- PostgreSQL local da co san (database: `plantcare`, user: `postgres`, password: `12345`)
- GitHub Token co quyen doc private packages (neu pull image tu GHCR)

## 2. Tao Database (Neu Chua Co)

```bash
psql -U postgres -c "CREATE DATABASE plantcare;"
```

## 3. Pull Images Tu GHCR (Khuyen Nghi)

Cac image da duoc build va push san len GitHub Container Registry boi CI/CD. Co the pull ve dung ngay:

```bash
# Gateway Service (tu branch test_CICD_Gateway)
docker pull ghcr.io/tanhluu/plantcare-gateway:test_cicd_gateway-980afa2

# IAM Service (tu branch test_CICD_IAM)
docker pull ghcr.io/tanhluu/plantcare-iam:test_cicd_iam-5a297c4

# Core Service (tu branch test_CICD_Core)
docker pull ghcr.io/tanhluu/plantcare-core:test_cicd_core-4efe984

# AI Service (tu branch test_CICD_AI) - image moi nhat
docker pull ghcr.io/tanhluu/plantcare-ai:test_cicd_ai-bc4345d
```

> Tag moi hon co the lay tu GitHub Actions -> tab "Packages" hoac tu workflow run tuong ung.

## 4. Hoac Build Local (Neu Can)

> IAM va Core can GH_TOKEN de pull `PlantCare.Shared.*` packages tu GitHub Packages.

```bash
# IAM Service
docker build -t plantcare-iam:test -f IAM_Service/Dockerfile --build-arg GH_TOKEN=$GH_TOKEN .

# Core Service
docker build -t plantcare-core:test -f Core_Service/Dockerfile --build-arg GH_TOKEN=$GH_TOKEN .

# AI Service
docker build -t plantcare-ai:test -f AI_Service/Dockerfile --build-arg GH_TOKEN=$GH_TOKEN .

# Gateway Service (khong can GH_TOKEN - chi dung proto Embed)
docker build -t gateway-service:latest -f Gateway_Service/Dockerfile .
```

## 5. Tao Network Chung

Tat ca cac service (gateway, iam, core, ai) phai cung nam tren network `plantcare-network` de giao tiep noi bo.

```bash
docker network create plantcare-network
```

## 6. Chay Tung Service

> Luu y: `ConnectionStrings__DefaultConnection` tro ve `host.docker.internal` — Postgres local chay tren may host.

```bash
# Chay IAM Service (image GHCR - tag moi nhat)
docker run -d --name iam-service --network plantcare-network -p 5004:5004 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e "ASPNETCORE_URLS=http://+:5004" \
  -e "ConnectionStrings__DefaultConnection=Host=host.docker.internal;Database=plantcare;Username=postgres;Password=12345;Search Path=iam,public" \
  ghcr.io/tanhluu/plantcare-iam:test_cicd_iam-5a297c4

# Chay Core Service (image GHCR - tag moi nhat)
docker run -d --name core-service --network plantcare-network -p 5005:5005 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e "ASPNETCORE_URLS=http://+:5005" \
  -e "ConnectionStrings__DefaultConnection=Host=host.docker.internal;Database=plantcare;Username=postgres;Password=12345;Search Path=core,public" \
  -e "GrpcServices__IAM=http://iam-service:50011" \
  -e "GrpcServices__AI=http://ai-service:5006" \
  ghcr.io/tanhluu/plantcare-core:test_cicd_core-4efe984

# Chay AI Service (image GHCR - tag moi nhat, listen tren 5006)
docker run -d --name ai-service --network plantcare-network -p 5006:5006 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e "ASPNETCORE_URLS=http://+:5006" \
  -e "ConnectionStrings__DefaultConnection=Host=host.docker.internal;Database=plantcare;Username=postgres;Password=12345;Search Path=ai,public" \
  ghcr.io/tanhluu/plantcare-ai:test_cicd_ai-bc4345d

# Chay Gateway Service (image GHCR)
docker run -d --name gateway-service --network plantcare-network -p 52020:52020 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  ghcr.io/tanhluu/plantcare-gateway:test_cicd_gateway-980afa2
```

## 7. Kiem Tra Containers

```bash
docker ps --format "table {{.Names}}\t{{.Image}}\t{{.Status}}\t{{.Ports}}"

# Xac nhan ca 4 container deu cung network plantcare-network
docker network inspect plantcare-network --format "{{range .Containers}}{{.Name}} {{end}}"
```

Ket qua mong doi:

```
NAMES             IMAGE                                                                          STATUS    PORTS
gateway-service   ghcr.io/tanhluu/plantcare-gateway:test_cicd_gateway-980afa2                    Up        0.0.0.0:52020->52020/tcp
iam-service       ghcr.io/tanhluu/plantcare-iam:test_cicd_iam-5a297c4                            Up        0.0.0.0:5004->5004/tcp
core-service      ghcr.io/tanhluu/plantcare-core:test_cicd_core-4efe984                          Up        0.0.0.0:5005->5005/tcp
ai-service        ghcr.io/tanhluu/plantcare-ai:test_cicd_ai-bc4345d                             Up        0.0.0.0:5006->5006/tcp
```

## 8. Kiem Tra Logs

```bash
docker logs -f gateway-service
docker logs -f iam-service
docker logs -f core-service
docker logs -f ai-service
```

## 9. Dung va Xoa Tat Ca

```bash
# Dung containers
docker stop gateway-service iam-service core-service ai-service

# Xoa containers
docker rm gateway-service iam-service core-service ai-service

# Xoa network (chi khi khong con service nao dung)
docker network rm plantcare-network
```

## 10. Ports

| Service | Container Port | Host Port |
|---------|----------------|-----------|
| Gateway | 52020          | 52020     |
| IAM     | 5004           | 5004      |
| Core    | 5005           | 5005      |
| AI      | 5006           | 5006      |

## 11. Test API

Truy cap Gateway: `http://localhost:52020`

Vi du login:

```bash
curl -X POST http://localhost:52020/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"test@example.com","password":"password123"}'
```

## 12. Reset Hoan Toan

```bash
# Dung va xoa tat ca containers
docker stop $(docker ps -aq) 2>/dev/null
docker rm $(docker ps -aq) 2>/dev/null

# Xoa network
docker network rm plantcare-network 2>/dev/null

# Tao lai network
docker network create plantcare-network

# Pull lai image moi nhat tu GHCR
docker pull ghcr.io/tanhluu/plantcare-gateway:test_cicd_gateway-980afa2
docker pull ghcr.io/tanhluu/plantcare-iam:test_cicd_iam-5a297c4
docker pull ghcr.io/tanhluu/plantcare-core:test_cicd_core-4efe984
docker pull ghcr.io/tanhluu/plantcare-ai:test_cicd_ai-bc4345d

# Build lai image local cho IAM va Core (neu can)
docker build -t plantcare-iam:test -f IAM_Service/Dockerfile --build-arg GH_TOKEN=$GH_TOKEN .
docker build -t plantcare-core:test -f Core_Service/Dockerfile --build-arg GH_TOKEN=$GH_TOKEN .

# Chay lai cac lenh docker run o section 6
```
