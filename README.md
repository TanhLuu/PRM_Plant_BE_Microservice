# PlantCare Backend

Backend of a plant care app: owners track their plants and care history, ask experts for advice over
real-time chat, and get quick answers from an AI assistant. Built as .NET 8 microservices behind an API gateway.

Clients: [mobile app (Flutter)](https://github.com/TanhLuu/Plant_FE) and
[admin/expert dashboard (Next.js)](https://github.com/TanhLuu/Plant_FE_Web).

## Architecture

```mermaid
flowchart LR
    Mobile[Mobile app] --> Gateway
    Web[Web dashboard] --> Gateway
    Gateway[Gateway<br/>Ocelot] --> IAM[IAM service]
    Gateway --> Core[Core service]
    Gateway --> AI[AI service]
    Core -- gRPC --> IAM
    AI --> Ollama
    IAM --> DB[(PostgreSQL<br/>one schema per service)]
    Core --> DB
    AI --> DB
```

| Service | Responsibility |
|---|---|
| `Gateway_Service` | Only public entry point: routing, WebSocket proxying, CORS, rate limits |
| `IAM_Service` | Accounts, roles (User, Expert, Admin), JWT and refresh tokens, password reset |
| `Core_Service` | Plants, care logs, symptoms, consultations, chat and notifications (SignalR) |
| `AI_Service` | Plant care chatbot with conversation history, using a local Ollama model |
| `Shared` | Code and gRPC contracts used by several services |

The IAM, Core, and AI services are split into Api, Application, Domain, and Infrastructure projects; the gateway is a single Api project.
Sequence, class, and database diagrams are in [docs/PLANT_CARE_DIAGRAMS.md](docs/PLANT_CARE_DIAGRAMS.md) (Vietnamese).

## Security

- Every plant, consultation, chat, and notification request checks that the record belongs to the caller. An expert
  can read a plant only when asked about it. Records of others are reported as not found.
- Refresh tokens are stored as SHA-256 hashes and work once. Changing the password ends all sessions.
- Password reset codes expire after 5 minutes and 5 attempts, and responses do not reveal which emails exist.
- Login, registration, and password reset are limited to 10 requests per minute per IP address.
- Configuration has no default passwords or keys; the services refuse to start without a signing key.
- The gRPC ports have no authentication, so Docker Compose does not publish them.

## Run

Requires Docker.

```bash
cp .env.example .env   # then set the passwords and Jwt__Key
docker compose up --build
```

To use the images published on GitHub Packages instead of building them:

```bash
docker compose pull
docker compose up --no-build
```

The API is at `http://localhost:52020`. For the chatbot, also run [Ollama](https://ollama.com) and
`ollama pull llama3.2`.

To debug a service from an IDE, start the database with `docker compose up -d db`, set
`ConnectionStrings__DefaultConnection` in `.env`, and run the service's `Api` project. Swagger is served at its root:
IAM on port 5004, Core on 5005, AI on 5006.

## Test

```bash
dotnet test
```

The integration tests start PostgreSQL in a container, so Docker must be running. They cover access control between
users, chat over SignalR, token rotation, and password reset. GitHub Actions runs the tests and builds the image of
each changed service.
