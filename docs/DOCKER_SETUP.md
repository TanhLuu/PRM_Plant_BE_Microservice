# PlantCare Docker Quick Start

## Tạo Network

```powershell
docker network create plant-network
```

## Pull Images

```powershell
# AI Service
docker pull ghcr.io/tanhluu/ai-service:test_cicd_ai-8c92a35cab9a918f81b04cf6c4e1168672ea8808

# Gateway Service
docker pull ghcr.io/tanhluu/plantcare-gateway:test_cicd_gateway-36219af
```

## Khởi động Services

```powershell
# AI Service
docker run -d --name ai-service --network plant-network -p 8080:8080 ghcr.io/tanhluu/ai-service:test_cicd_ai-8c92a35cab9a918f81b04cf6c4e1168672ea8808

# Gateway Service
docker run -d --name gateway-service --network plant-network -p 52020:52020 ghcr.io/tanhluu/plantcare-gateway:test_cicd_gateway-36219af
```

## Kiểm tra

```powershell
docker ps
docker logs ai-service
docker logs gateway-service
```

## Redeploy (khi có image mới)

```powershell
docker stop ai-service && docker rm ai-service
docker run -d --name ai-service --network plant-network -p 8080:8080 ghcr.io/tanhluu/ai-service:test_cicd_ai-8c92a35cab9a918f81b04cf6c4e1168672ea8808

docker stop gateway-service && docker rm gateway-service
docker run -d --name gateway-service --network plant-network -p 52020:52020 ghcr.io/tanhluu/plantcare-gateway:test_cicd_gateway-36219af
```
