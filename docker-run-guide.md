# Hướng Dẫn Build và Chạy Docker Services

## 1. Yêu Cầu

- Docker Desktop đã được cài đặt và đang chạy
- PostgreSQL local đã có sẵn (database: `plantcare`)
- GitHub Token có quyền đọc private packages (nếu cần)

## 2. Tạo Database (Nếu Chưa Có)

```bash
psql -U postgres -c "CREATE DATABASE plantcare;"
```

## 3. Build Docker Images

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

## 4. Tạo Network

```bash
docker network create plantcare-network
```

## 5. Chạy Tất Cả Services

```bash
# Chạy IAM Service
docker run -d --name iam-service --network plantcare-network -p 5004:5004 \
  -e ConnectionStrings__DefaultConnection="Host=host.docker.internal;Database=plantcare;Username=postgres;Password=YOUR_PASSWORD" \
  plantcare-iam:test

# Chạy Core Service
docker run -d --name core-service --network plantcare-network -p 5005:5005 \
  -e ConnectionStrings__DefaultConnection="Host=host.docker.internal;Database=plantcare;Username=postgres;Password=YOUR_PASSWORD" \
  plantcare-core:test

# Chạy AI Service
docker run -d --name ai-service --network plantcare-network -p 5006:5006 \
  -e ConnectionStrings__DefaultConnection="Host=host.docker.internal;Database=plantcare;Username=postgres;Password=YOUR_PASSWORD" \
  plantcare-ai:test

# Chạy Gateway Service
docker run -d --name gateway-service --network plantcare-network -p 52020:52020 \
  gateway-service:latest
```

## 6. Kiểm Tra Containers

```bash
docker ps --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}"
```

## 7. Kiểm Tra Logs

```bash
docker logs -f gateway-service
docker logs -f iam-service
docker logs -f core-service
docker logs -f ai-service
```

## 8. Dừng và Xóa Tất Cả

```bash
# Dừng containers
docker stop gateway-service iam-service core-service ai-service

# Xóa containers
docker rm gateway-service iam-service core-service ai-service

# Xóa network
docker network rm plantcare-network
```

## 9. Ports

| Service | Port |
|---------|------|
| Gateway | 52020 |
| IAM | 5004 |
| Core | 5005 |
| AI | 5006 |

## 10. Test API

Truy cập Gateway: `http://localhost:52020`

Ví dụ login:
```bash
curl -X POST http://localhost:52020/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"test@example.com","password":"password123"}'
```

## 11. Reset Hoàn Toàn

```bash
# Dừng và xóa tất cả
docker stop $(docker ps -aq) 2>/dev/null
docker rm $(docker ps -aq) 2>/dev/null

# Xóa network
docker network rm plantcare-network 2>/dev/null

# Build lại từ đầu
docker build -t plantcare-iam:test -f IAM_Service/Dockerfile --build-arg GH_TOKEN=YOUR_GITHUB_TOKEN . \
  && docker build -t plantcare-core:test -f Core_Service/Dockerfile --build-arg GH_TOKEN=YOUR_GITHUB_TOKEN . \
  && docker build -t plantcare-ai:test -f AI_Service/Dockerfile --build-arg GH_TOKEN=YOUR_GITHUB_TOKEN . \
  && docker build -t gateway-service:latest -f Gateway_Service/Dockerfile .

# Tạo network và chạy lại
docker network create plantcare-network
# ... (các lệnh docker run ở section 5)
```
