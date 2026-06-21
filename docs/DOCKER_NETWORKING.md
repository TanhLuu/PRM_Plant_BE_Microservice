# Hướng Dẫn Kết Nối Docker Containers (Gateway + AI Service)

## Vấn Đề

Docker containers chạy trong network riêng biệt. Mặc định, chúng không thể giao tiếp với nhau qua tên container.

## Giải Pháp

### Cách 1: Tạo Network Chung (Khuyên Dùng)

**Bước 1:** Tạo network (chỉ làm 1 lần)

```bash
docker network create plant-network
```

**Bước 2:** Kết nối containers hiện có vào network (nhớ đặt tên container trước khi chạy image)

```bash
docker network connect plant-network plantcare-gateway
docker network connect plant-network ai-service
```

> Container names: `plantcare-gateway` và `ai-service` (đặt khi chạy docker run với `--name`)

**Bước 3:** Kiểm tra kết nối

```bash
docker network inspect plant-network
```

Kiểm tra phần `Containers` trong output để xác nhận cả 2 đã được thêm vào.

**Bước 4:** Cập nhật Ocelot config

Trong file `ocelot.json` của Gateway, sửa downstream URL cho AI routes:

```json
"DownstreamHostAndPorts": [
  {
    "Host": "ai-service",  // Tên container AI Service
    "Port": 8080
  }
]
```

---

### Cách 2: Xóa và Chạy Lại với Network

Nếu Cách 1 không hoạt động:

```bash
# Xóa containers cũ
docker stop optimistic_varahamihira sad_kilby
docker rm optimistic_varahamihira sad_kilby

# Chạy lại với network
docker run -d --name gateway --network plant-network -p 52020:52020 ghcr.io/tanhluu/plantcare-gateway:test_cicd_gateway-e6b5679
docker run -d --name ai-service --network plant-network ghcr.io/tanhluu/ai-service:test_cicd_ai
```

> **Lưu ý:** `--name` giúp đặt tên cố định cho container thay vì tên ngẫu nhiên (VD: `optimistic_varahamihira`, `sad_kilby`)

---

### Cách 3: Docker Compose (Tốt Nhất)

**Tạo file `docker-compose.yml`:**

```yaml
version: '3.8'

services:
  gateway:
    image: ghcr.io/tanhluu/plantcare-gateway:test_cicd_gateway-e6b5679
    container_name: gateway
    ports:
      - "52020:52020"
    networks:
      - plant-network

  ai-service:
    image: ghcr.io/tanhluu/ai-service:test_cicd_ai
    container_name: ai-service
    networks:
      - plant-network

networks:
  plant-network:
    driver: bridge
```

**Chạy:**
```bash
docker-compose up -d
```

Trong Docker Desktop, chỉ cần kéo file `docker-compose.yml` vào và bấm Run.

---

## Kiểm Tra

```bash
# Vào container gateway
docker exec -it gateway /bin/sh

# Ping AI service
ping ai-service
# Hoặc ping bằng tên container cũ
ping sad_kilby
```

---

## Lưu Ý Quan Trọng

1. **Tên container thay đổi:** Docker Desktop gán tên ngẫu nhiên (`optimistic_varahamihira`, `sad_kilby`). Nên đặt tên cố định bằng `--name` khi run.

2. **Ocelot config:** Downstream URL phải trùng với tên container thật của AI Service.

3. **Restart:** Sau khi reconnect network, có thể cần restart containers:
   ```bash
   docker restart gateway ai-service
   ```
