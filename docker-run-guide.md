# Hướng Dẫn Build và Chạy Docker Services

## 1. Yêu Cầu

- Docker Desktop đã được cài đặt và đang chạy
- PostgreSQL local đã có sẵn (database: `plantcare`, user: `postgres`, password: `12345`)
- GitHub Token có quyền đọc private packages (nếu pull image từ GHCR)

## 2. Tạo Database (Nếu Chưa Có)

```bash
psql -U postgres -c "CREATE DATABASE plantcare;"
```

## 3. Pull Images Từ GHCR (Khuyến Nghị)

Các image đã được build và push sẵn lên GitHub Container Registry bởi CI/CD. Có thể pull về dùng ngay:

```bash
# Gateway Service (từ branch test_CICD_Gateway)
docker pull ghcr.io/tanhluu/plantcare-gateway:test_cicd_gateway-980afa2

# AI Service (từ branch test_CICD_AI)
docker pull ghcr.io/tanhluu/ai-service:test_cicd_ai-8c92a35cab9a918f81b04cf6c4e1168672ea8808
```

> Tag mới hơn có thể lấy từ GitHub Actions → tab "Packages" hoặc từ workflow run tương ứng.

## 4. Hoặc Build Local (Nếu Cần)

```bash
# IAM Service
docker build -t plantcare-iam:test -f IAM_Service/Dockerfile --build-arg GH_TOKEN=YOUR_GITHUB_TOKEN .

# Core Service
docker build -t plantcare-core:test -f Core_Service/Dockerfile --build-arg GH_TOKEN=YOUR_GITHUB_TOKEN .

# AI Service
docker build -t plantcare-ai:test -f AI_Service/Dockerfile --build-arg GH_TOKEN=YOUR_GITHUB_TOKEN .

# Gateway Service
docker build -t gateway-service:latest -f Gateway_Service/Dockerfile .
```

## 5. Tạo Network Chung

Tất cả các service (gateway, iam, core, ai) phải cùng nằm trên network `plantcare-network` để giao tiếp nội bộ.

```bash
docker network create plantcare-network
```

## 6. Chạy Từng Service

> Lưu ý: `ConnectionStrings__DefaultConnection` trỏ về `host.docker.internal` — Postgres local chạy trên máy host.

```bash
# Chạy IAM Service
docker run -d --name iam-service --network plantcare-network -p 5004:5004 \
  -e "ConnectionStrings__DefaultConnection=Host=host.docker.internal;Database=plantcare;Username=postgres;Password=12345" \
  plantcare-iam:test

# Chạy Core Service
docker run -d --name core-service --network plantcare-network -p 5005:5005 \
  -e "ConnectionStrings__DefaultConnection=Host=host.docker.internal;Database=plantcare;Username=postgres;Password=12345" \
  plantcare-core:test

# Chạy AI Service (image GHCR)
docker run -d --name ai-service --network plantcare-network -p 5006:5006 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e "ConnectionStrings__DefaultConnection=Host=host.docker.internal;Database=plantcare;Username=postgres;Password=12345" \
  ghcr.io/tanhluu/ai-service:test_cicd_ai-8c92a35cab9a918f81b04cf6c4e1168672ea8808

# Chạy Gateway Service (image GHCR)
docker run -d --name gateway-service --network plantcare-network -p 52020:52020 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  ghcr.io/tanhluu/plantcare-gateway:test_cicd_gateway-980afa2
```

## 7. Kiểm Tra Containers

```bash
docker ps --format "table {{.Names}}\t{{.Image}}\t{{.Status}}\t{{.Ports}}"

# Xác nhận cả 4 container đều cùng network plantcare-network
docker network inspect plantcare-network --format "{{range .Containers}}{{.Name}} {{end}}"
```

Kết quả mong đợi:

```
NAMES             IMAGE                                                                          STATUS    PORTS
gateway-service   ghcr.io/tanhluu/plantcare-gateway:test_cicd_gateway-980afa2                    Up        0.0.0.0:52020->52020/tcp
iam-service       plantcare-iam:test                                                             Up        0.0.0.0:5004->5004/tcp
core-service      plantcare-core:test                                                            Up        0.0.0.0:5005->5005/tcp
ai-service        ghcr.io/tanhluu/ai-service:test_cicd_ai-8c92a35cab9a918f81b04cf6c4e1168672ea8808   Up   0.0.0.0:5006->5006/tcp
```

## 8. Kiểm Tra Logs

```bash
docker logs -f gateway-service
docker logs -f iam-service
docker logs -f core-service
docker logs -f ai-service
```

## 9. Dừng và Xóa Tất Cả

```bash
# Dừng containers
docker stop gateway-service iam-service core-service ai-service

# Xóa containers
docker rm gateway-service iam-service core-service ai-service

# Xóa network (chỉ khi không còn service nào dùng)
docker network rm plantcare-network
```

## 10. Ports

| Service | Container Port | Host Port |
|---------|----------------|-----------|
| Gateway | 52020          | 52020     |
| IAM     | 5004           | 5004      |
| Core    | 5005           | 5005      |
| AI      | 8080 (internal) / 5006 (host) | 5006 |

## 11. Test API

Truy cập Gateway: `http://localhost:52020`

Ví dụ login:

```bash
curl -X POST http://localhost:52020/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"test@example.com","password":"password123"}'
```

## 12. Reset Hoàn Toàn

```bash
# Dừng và xóa tất cả containers
docker stop $(docker ps -aq) 2>/dev/null
docker rm $(docker ps -aq) 2>/dev/null

# Xóa network
docker network rm plantcare-network 2>/dev/null

# Tạo lại network
docker network create plantcare-network

# Pull lại image mới nhất từ GHCR
docker pull ghcr.io/tanhluu/plantcare-gateway:test_cicd_gateway-980afa2
docker pull ghcr.io/tanhluu/ai-service:test_cicd_ai-8c92a35cab9a918f81b04cf6c4e1168672ea8808

# Build lại image local cho IAM và Core (nếu cần)
docker build -t plantcare-iam:test -f IAM_Service/Dockerfile --build-arg GH_TOKEN=YOUR_GITHUB_TOKEN .
docker build -t plantcare-core:test -f Core_Service/Dockerfile --build-arg GH_TOKEN=YOUR_GITHUB_TOKEN .

# Chạy lại các lệnh docker run ở section 6
```
