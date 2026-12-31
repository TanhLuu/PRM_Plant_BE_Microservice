# Huong dan chay bang Docker

## 1. Yeu cau

Docker Desktop. Khong can cai .NET, PostgreSQL hay token GitHub.

## 2. Cau hinh

```bash
cp .env.example .env
```

Dien it nhat `POSTGRES_PASSWORD`, `Jwt__Key` (tu 32 ky tu), `SeedAdmin__Email` va `SeedAdmin__Password`.
Dat them `DemoData__Password` neu muon co san tai khoan `expert@plantcare.com` va `user@plantcare.com`.

## 3. Chay

```bash
docker compose up --build -d
docker compose ps
```

Moi service tu cap nhat database cua minh khi khoi dong.

| Service    | Port trong mang Docker  | Port tren may     |
|------------|-------------------------|-------------------|
| Gateway    | 52020                   | 52020             |
| IAM        | 5004 (REST), 50011 (gRPC) | khong mo        |
| Core       | 5005 (REST), 5007 (gRPC)  | khong mo        |
| AI         | 5006                    | khong mo          |
| PostgreSQL | 5432                    | 5433 (localhost)  |

## 4. Kiem tra

```bash
curl http://localhost:52020/api/health

curl -X POST http://localhost:52020/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"<SeedAdmin__Email>","password":"<SeedAdmin__Password>"}'
```

## 5. Chatbot (tuy chon)

Chatbot dung Ollama chay tren may:

```bash
ollama pull llama3.2:latest
```

## 6. Xem log va dung

```bash
docker compose logs -f core-service
docker compose down        # giu du lieu
docker compose down -v     # xoa ca database cua PlantCare
```

## 7. Database tao tu phien ban cu

Core va AI truoc day tao bang ma khong ghi lai lich su migration, nen database cu bao loi
"relation already exists" khi khoi dong. Cach don gian nhat la dung database moi. Sao luu du lieu can giu truoc khi xoa.
