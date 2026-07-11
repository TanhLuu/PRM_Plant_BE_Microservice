# PlantCare Microservices — Sequence & Class Diagrams

> File này chứa **19 sequence diagrams** (12 happy-path chính + 7 flow bổ sung) và **5 class diagrams** (1 cho mỗi service + 1 ERD database) mô tả toàn bộ luồng hoạt động của hệ thống **PlantCare**.
> Mở preview trong VSCode (extension *Markdown Preview Mermaid Support*) hoặc GitHub để xem sơ đồ render trực tiếp.

---

## 📑 Mục lục

### Sequence Diagrams — Core Flows (1-12)
1. [User Registration](#1-user-registration)
2. [User Login](#2-user-login)
3. [Refresh Token](#3-refresh-token)
4. [Create Plant](#4-create-plant)
5. [Log Care Activity](#5-log-care-activity)
6. [Consultation Request](#6-consultation-request)
7. [Expert Accept / Complete](#7-expert-accept--complete)
8. [Expert Rating](#8-expert-rating)
9. [Consultation Chat (Realtime)](#9-consultation-chat-realtime)
10. [AI Chat (Ollama)](#10-ai-chat-ollama)
11. [Real-time Notification](#11-real-time-notification)
12. [Dashboard Stats](#12-dashboard-stats)

### Sequence Diagrams — Extended Flows (13-19)
13. [Forgot / Reset Password](#13-forgot--reset-password)
14. [Resend Verification Code](#14-resend-verification-code)
15. [Update / Delete Plant](#15-update--delete-plant)
16. [Admin: Create Expert](#16-admin-create-expert)
17. [Admin: Deactivate / Activate User](#17-admin-deactivate--activate-user)
18. [gRPC: Core → IAM Lookup](#18-grpc-core--iam-lookup)
19. [Gateway: JWT → WebSocket Token](#19-gateway-jwt--websocket-token)

### Class Diagrams (theo từng service)
- [IAM Service](#-class-diagram-iam-service)
- [Core Service](#-class-diagrams-core-service-tách-theo-3-nhóm-nghiệp-vụ)
  - [Core 1 — Plant & Care](#-core-1--plant--care)
  - [Core 2 — Consultation & Expert](#-core-2--consultation--expert)
  - [Core 3 — Notification & Dashboard](#-core-3--notification--dashboard)
- [AI Service](#-class-diagram-ai-service)
- [Gateway Service](#-class-diagram-gateway-service)
- [Entity-Relationship (Database)](#-entity-relationship-diagram-database)

---

# 🔁 Sequence Diagrams

---

## 1. User Registration

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant GW as Gateway :52020
    participant IAM as IAM Service :5004
    participant DB as PostgreSQL (iam)

    U->>GW: POST /api/auth/register<br/>{email, password, fullName}
    GW->>IAM: Forward request
    IAM->>IAM: Validate input<br/>(email format, password strength)
    alt Input invalid
        IAM-->>GW: 400 Bad Request
        GW-->>U: Validation error
    else Input valid
        IAM->>IAM: Hash password (BCrypt)
        IAM->>DB: INSERT INTO iam.users
        DB-->>IAM: userId (created)
        IAM->>DB: INSERT INTO iam.verification_codes<br/>(code 6 digits, 5 min TTL)
        IAM-->>GW: 201 {userId, message}
        GW-->>U: Registration success
    end
```

---

## 2. User Login

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant GW as Gateway
    participant IAM as IAM Service
    participant DB as PostgreSQL

    U->>GW: POST /api/auth/login<br/>{email, password}
    GW->>IAM: Forward
    IAM->>DB: SELECT user by email
    DB-->>IAM: User record
    alt User not found or inactive
        IAM-->>GW: 401 Unauthorized
        GW-->>U: Invalid credentials
    else Valid user
        IAM->>IAM: BCrypt.Verify(password, hash)
        alt Wrong password
            IAM-->>GW: 401 Unauthorized
        else Correct password
            IAM->>IAM: Generate JWT (HS256, 1h TTL)
            IAM->>IAM: Generate RefreshToken (random 64 bytes)
            IAM->>DB: INSERT refresh_tokens
            IAM-->>GW: 200 {accessToken, refreshToken, user}
            GW-->>U: Login success
        end
    end
```

---

## 3. Refresh Token

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant IAM as IAM Service
    participant DB as PostgreSQL

    U->>IAM: POST /api/auth/refresh {refreshToken}
    IAM->>DB: SELECT refresh_token
    alt Token invalid / revoked / expired
        IAM-->>U: 401 Unauthorized
    else Token valid
        IAM->>DB: UPDATE refresh_tokens SET IsRevoked=true
        IAM->>IAM: Generate new JWT + new RefreshToken
        IAM->>DB: INSERT new refresh_token
        IAM-->>U: 200 {accessToken, refreshToken}
    end
```

---

## 4. Create Plant

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant GW as Gateway
    participant Core as Core Service :5005
    participant DB as PostgreSQL (core)

    U->>GW: POST /api/plants<br/>Bearer JWT<br/>{plantName, speciesId, location, imageUrl, notes}
    GW->>Core: Forward + JWT
    Core->>Core: Authorize (JWT → userId)
    Core->>DB: SELECT species by speciesId
    alt Species exists
        Core->>Core: nextWateringAt = now + RecommendedWaterIntervalDays
    end
    Core->>DB: INSERT INTO core.plants
    DB-->>Core: plantId
    Core-->>GW: 201 {plant}
    GW-->>U: Plant created
```

---

## 5. Log Care Activity

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant Core as Core Service
    participant DB as PostgreSQL

    U->>Core: POST /api/care/{plantId}/log<br/>{actionType, notes, actionDate}
    Core->>DB: SELECT plant by plantId
    alt Plant not found
        Core-->>U: 400 Bad Request
    else Found
        Core->>DB: INSERT care_log
        alt actionType = Watering
            Core->>DB: UPDATE plants SET LastWateredAt = actionDate
        else actionType = Fertilizing
            Core->>DB: UPDATE plants SET LastFertilizedAt = actionDate
        end
        Core-->>U: 200 {careLog}
    end
```

---

## 6. Consultation Request

```mermaid
sequenceDiagram
    autonumber
    actor U as User (Client)
    participant GW as Gateway
    participant Core as Core Service
    participant IAM as IAM Service :50011 (gRPC)
    participant DB as PostgreSQL
    participant NotifHub as SignalR NotificationHub

    U->>GW: POST /api/consultations<br/>{plantId, expertId?, subject, description, severity}
    GW->>Core: Forward + JWT
    Core->>DB: Validate plant (owner = userId)
    alt Plant invalid
        Core-->>U: 400 Bad Request
    else Valid
        opt expertId provided
            Core->>IAM: gRPC GetUserById(expertId)
            IAM-->>Core: Expert info
        end
        Core->>DB: INSERT consultation_requests<br/>Status = Pending
        Core-->>U: 201 {consultation}
        opt Expert assigned
            Note over Core,NotifHub: (Notification triggered on Accept step)
        end
    end
```

---

## 7. Expert Accept / Complete

```mermaid
sequenceDiagram
    autonumber
    actor E as Expert
    participant Core as Core Service
    participant DB as PostgreSQL
    participant NotifHub as SignalR
    actor U as User

    rect rgb(245,245,245)
        Note over E,U: ACCEPT
        E->>Core: PUT /api/Expert/{id}/accept
        Core->>DB: UPDATE consultations<br/>SET Status=Accepted, ExpertId=expertId
        Core->>Core: NotificationService.CreateAsync(...)
        Core->>DB: INSERT notification
        Core->>NotifHub: Push "ReceiveNotification" → user_{userId}
        NotifHub-->>U: 🔔 Consultation accepted
    end

    rect rgb(245,245,245)
        Note over E,U: COMPLETE / REJECT
        E->>Core: PUT /api/Expert/{id}/complete<br/>{expertNotes, recommendations, status}
        alt Status not in [Completed, Rejected]
            Core-->>E: 400 Invalid status
        else Completed but no chat message
            Core-->>E: 400 Must chat before complete
        else Valid
            Core->>DB: UPDATE consultations<br/>Status=Completed/Rejected, ResolvedAt=now
            Core->>NotifHub: Push notification → user
            Core-->>E: 200 {consultation}
        end
    end
```

---

## 8. Expert Rating

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant Core as Core Service
    participant DB as PostgreSQL
    participant IAM as IAM Service (gRPC)

    U->>Core: POST /api/consultations/{id}/rate<br/>{ratingScore (1-5), comment}
    Core->>Core: Validate score range
    Core->>DB: SELECT consultation
    alt Not Completed OR already rated OR not owner
        Core-->>U: 400 Bad Request
    else Valid
        Core->>DB: INSERT expert_rating
        Core->>DB: SELECT all ratings of expert
        Core->>DB: SELECT/UPDATE expert_profile<br/>(Avg = AVG, Count = COUNT)
        Core->>IAM: gRPC GetUserById(userId)
        IAM-->>Core: User name + avatar
        Core-->>U: 200 {ratingDto}
    end
```

---

## 9. Consultation Chat (Realtime)

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    actor E as Expert
    participant Hub as ChatHub<br/>(/hubs/chat)
    participant Core as Core Service
    participant IAM as IAM Service (gRPC)
    participant DB as PostgreSQL
    participant NotifHub as NotificationHub

    Note over U,Hub: WebSocket connection<br/>(token via ?access_token=...)
    U->>Hub: JoinConsultation(consultationId)
    Hub->>Core: ChatService.MarkAsReadAsync
    Core->>DB: UPDATE chat_messages SET IsRead=true
    Hub->>Hub: Add Connection → group<br/>Consultation_{id}

    U->>Hub: SendMessage(consultationId, {content})
    Hub->>Core: ChatService.SaveMessageAsync
    Core->>DB: Validate participant
    Core->>DB: INSERT chat_message
    Core->>IAM: gRPC GetUserById(senderId)
    IAM-->>Core: Sender info
    Core->>Core: NotificationService.CreateAsync<br/>(fire-and-forget)
    Core->>NotifHub: Push notification → receiver
    Hub-->>U: ReceiveMessage (broadcast group)
    Hub-->>E: ReceiveMessage (broadcast group)
```

---

## 10. AI Chat (Ollama)

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant AI as AI Service :5006
    participant DB as PostgreSQL (ai)
    participant Ollama as Ollama LLM<br/>(llama3.2:latest)

    U->>AI: POST /api/ai-assistant/chat<br/>Bearer JWT<br/>{message}
    AI->>AI: Extract userId from JWT
    AI->>DB: SELECT last 10 chat_history<br/>ORDER BY CreatedAt DESC
    DB-->>AI: History
    AI->>AI: Build prompt<br/>(system + history + user message)
    AI->>Ollama: POST /api/chat<br/>{model, messages, options}
    Ollama-->>AI: {message: {role: assistant, content}}
    AI->>DB: INSERT chat_history (user)
    AI->>DB: INSERT chat_history (assistant)
    AI-->>U: 200 {message, timestamp}
```

---

## 11. Real-time Notification

```mermaid
sequenceDiagram
    autonumber
    participant Core as Core Service<br/>(any business flow)
    participant Notif as NotificationService
    participant DB as PostgreSQL
    participant Broadcaster as NotificationBroadcaster
    participant Hub as NotificationHub<br/>(/hubs/notification)
    actor U as User (WebSocket client)

    Note over U,Hub: User connected<br/>Joined group user_{userId}

    Core->>Notif: CreateAsync(request)
    Notif->>DB: INSERT notification
    DB-->>Notif: notificationId
    Notif->>Broadcaster: BroadcastNotificationAsync(dto, userId)
    Broadcaster->>Hub: Clients.Group(user_{userId})<br/>.SendAsync("ReceiveNotification", dto)
    Hub-->>U: 🔔 ReceiveNotification event

    U->>Core: PUT /api/notifications/{id}/read
    Core->>DB: UPDATE IsRead=true, ReadAt=now
    Core-->>U: 200 OK
```

---

## 12. Dashboard Stats

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant Core as Core Service
    participant DB as PostgreSQL (core)
    participant IAM as IAM Service (gRPC)

    rect rgb(245,245,245)
        Note over U,IAM: USER DASHBOARD
        U->>Core: GET /api/dashboard/user
        Core->>DB: COUNT plants, consultations, care_logs
        Core-->>U: 200 {totalPlants, plantsNeedingWater,<br/>totalConsultations, totalCareActions...}
    end

    rect rgb(245,245,245)
        Note over U,IAM: ADMIN DASHBOARD
        actor A as Admin
        A->>Core: GET /api/admin/stats
        Core->>DB: COUNT plants, consultations
        Core->>IAM: gRPC GetUserCount
        IAM-->>Core: {totalUsers, expertsCount}
        Core-->>A: 200 {adminStats}
    end
```

---

## 13. Forgot / Reset Password

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant GW as Gateway
    participant IAM as IAM Service
    participant DB as PostgreSQL (iam)
    participant SMTP as SMTP (Gmail)

    rect rgb(245,245,245)
        Note over U,SMTP: STEP 1 — Forgot Password
        U->>GW: POST /api/auth/forgot-password<br/>{email}
        GW->>IAM: route → AuthController
        IAM->>IAM: Validate email format
        IAM->>DB: SELECT user WHERE email
        alt Không tìm thấy user (hoặc đã verified=false)
            IAM-->>GW: 200 OK (mask email để tránh enumeration)
            GW-->>U: 200 OK
        else Tìm thấy user
            IAM->>IAM: Check rate-limit<br/>(max 5 lần / 15 phút qua ResetAttempts)
            alt Đã quá rate-limit
                IAM-->>GW: 429 Too Many Requests
                GW-->>U: 429 "Thử lại sau X phút"
            else Còn lượt
                IAM->>IAM: Generate reset token<br/>(RandomNumberGenerator + base64url)
                IAM->>IAM: Hash token (SHA256)
                IAM->>DB: INSERT password_reset_codes<br/>(hashedToken, userId, expiresAt=now+15')
                IAM->>SMTP: Send email với link<br/>https://app/reset?token=...
                SMTP-->>U: 📧 Email reset link
                IAM-->>GW: 200 OK
                GW-->>U: 200 OK "Đã gửi email"
            end
        end
    end

    rect rgb(245,245,245)
        Note over U,SMTP: STEP 2 — Reset Password
        U->>GW: POST /api/auth/reset-password<br/>{token, newPassword}
        GW->>IAM: route
        IAM->>IAM: Hash token (SHA256)
        IAM->>DB: SELECT reset_code WHERE hash<br/>AND used=false AND expiresAt>now
        alt Token invalid / hết hạn / đã dùng
            IAM-->>GW: 400 BadRequest
            GW-->>U: 400 "Token không hợp lệ"
        else Token hợp lệ
            IAM->>IAM: BCrypt.Hash(newPassword, workFactor=11)
            IAM->>DB: UPDATE user SET passwordHash
            IAM->>DB: UPDATE reset_code SET used=true
            IAM->>DB: DELETE refresh_tokens cũ<br/>(force logout tất cả thiết bị)
            IAM-->>GW: 200 OK
            GW-->>U: 200 OK "Đổi mật khẩu thành công"
        end
    end
```

---

## 14. Resend Verification Code

```mermaid
sequenceDiagram
    autonumber
    actor U as User (chưa verify email)
    participant GW as Gateway
    participant IAM as IAM Service
    participant DB as PostgreSQL (iam)
    participant SMTP as SMTP

    U->>GW: POST /api/auth/resend-verification<br/>{email}
    GW->>IAM: route → AuthController
    IAM->>DB: SELECT user WHERE email
    alt User không tồn tại
        IAM-->>GW: 200 OK (mask)
        GW-->>U: 200 OK
    else User đã verified=true
        IAM-->>GW: 400 "Email đã được xác thực"
        GW-->>U: 400
    else User tồn tại & chưa verified
        IAM->>IAM: Rate-limit: max 3 lần / 10 phút
        alt Quá rate-limit
            IAM-->>GW: 429 Too Many Requests
            GW-->>U: 429
        else Còn lượt
            IAM->>IAM: Generate 6-digit OTP
            IAM->>DB: DELETE codes cũ của user
            IAM->>DB: INSERT verification_codes<br/>(userId, otp, expiresAt=now+10')
            IAM->>SMTP: Send "Mã xác thực của bạn là XXXXXX"
            SMTP-->>U: 📧 Email OTP
            IAM-->>GW: 200 OK
            GW-->>U: 200 OK "Đã gửi lại mã"
        end
    end
```

---

## 15. Update / Delete Plant

```mermaid
sequenceDiagram
    autonumber
    actor U as User (chủ sở hữu)
    participant GW as Gateway
    participant Core as Core Service
    participant DB as PostgreSQL (core)

    rect rgb(245,245,245)
        Note over U,DB: UPDATE PLANT
        U->>GW: PUT /api/plants/{id}<br/>{name, species, location, ...}
        GW->>Core: route → PlantsController
        Core->>Core: Extract userId từ JWT
        Core->>DB: SELECT plant WHERE id AND<br/>IsDeleted=false
        alt Không tìm thấy
            Core-->>GW: 404 NotFound
            GW-->>U: 404
        else Có plant
            Core->>Core: Check owner:<br/>userId == plant.OwnerId ?
            alt Không phải owner
                Core-->>GW: 403 Forbidden
                GW-->>U: 403
            else Là owner
                Core->>DB: UPDATE plant SET ...<br/>(EntityState.Modified)
                Core->>DB: COMMIT
                Core-->>GW: 200 {updatedPlant}
                GW-->>U: 200 OK
            end
        end
    end

    rect rgb(245,245,245)
        Note over U,DB: DELETE PLANT (Soft Delete)
        U->>GW: DELETE /api/plants/{id}
        GW->>Core: route
        Core->>DB: SELECT plant WHERE id AND IsDeleted=false
        alt Không tồn tại hoặc đã xóa
            Core-->>GW: 404 NotFound
            GW-->>U: 404
        else Có plant
            Core->>Core: Check owner
            alt Không phải owner
                Core-->>GW: 403 Forbidden
                GW-->>U: 403
            else Là owner
                Core->>DB: UPDATE plant SET<br/>IsDeleted=true, DeletedAt=now
                Core->>DB: Soft delete cascading:<br/>UPDATE care_logs SET IsDeleted=true<br/>WHERE plantId={id}
                Core->>DB: COMMIT
                Core-->>GW: 204 NoContent
                GW-->>U: 204 OK
            end
        end
    end
```

---

## 16. Admin: Create Expert

```mermaid
sequenceDiagram
    autonumber
    actor A as Admin
    participant GW as Gateway
    participant IAM as IAM Service
    participant DB as PostgreSQL (iam)
    participant SMTP as SMTP

    A->>GW: POST /api/auth/create-expert<br/>Bearer JWT (Admin)<br/>{email, fullName, expertise}
    GW->>IAM: route → AuthController
    IAM->>IAM: Authorize: claim role=Admin
    alt Không phải Admin
        IAM-->>GW: 403 Forbidden
        GW-->>A: 403
    else Là Admin
        IAM->>DB: Check email exists
        alt Email đã tồn tại
            IAM-->>GW: 409 Conflict
            GW-->>A: 409 "Email đã dùng"
        else Email chưa có
            IAM->>IAM: Generate password ngẫu nhiên<br/>(12 ký tự: chữ hoa + thường + số + special)
            IAM->>IAM: BCrypt.Hash(password, workFactor=11)
            IAM->>DB: BEGIN transaction
            IAM->>DB: INSERT user<br/>(email, passwordHash,<br/>role=Expert, isActive=true,<br/>isVerified=true — bỏ qua bước OTP)
            IAM->>DB: INSERT expert_profile<br/>(userId, expertise, ...)<br/>(nếu có schema riêng)
            IAM->>DB: COMMIT
            IAM->>SMTP: Send email chứa<br/>credentials (email + plain password)<br/>+ link đăng nhập
            SMTP-->>A: 📧 Email credentials
            IAM-->>GW: 200 {expertId, message: "Đã gửi email"}
            GW-->>A: 200 OK
        end
    end
```

---

## 17. Admin: Deactivate / Activate User

```mermaid
sequenceDiagram
    autonumber
    actor A as Admin
    participant GW as Gateway
    participant IAM as IAM Service
    participant DB as PostgreSQL (iam)

    rect rgb(245,245,245)
        Note over A,DB: DEACTIVATE USER
        A->>GW: PUT /api/users/{id}/deactivate<br/>Bearer JWT (Admin)
        GW->>IAM: route
        IAM->>IAM: Authorize: role=Admin
        IAM->>DB: SELECT user WHERE id
        alt Không tồn tại
            IAM-->>GW: 404
            GW-->>A: 404
        else User là Admin
            IAM-->>GW: 400 "Không thể deactivate Admin"
            GW-->>A: 400
        else User là User/Expert
            IAM->>IAM: Check user.IsActive
            alt Đã inactive
                IAM-->>GW: 400 "User đã bị deactivate"
                GW-->>A: 400
            else Đang active
                IAM->>DB: UPDATE user SET<br/>IsActive=false, DeactivatedAt=now
                IAM->>DB: DELETE refresh_tokens<br/>(force logout ngay)
                IAM->>DB: COMMIT
                IAM-->>GW: 200 OK
                GW-->>A: 200 "Đã deactivate"
            end
        end
    end

    rect rgb(245,245,245)
        Note over A,DB: ACTIVATE USER
        A->>GW: PUT /api/users/{id}/activate<br/>Bearer JWT (Admin)
        GW->>IAM: route
        IAM->>IAM: Authorize: role=Admin
        IAM->>DB: SELECT user WHERE id
        alt Không tồn tại hoặc là Admin
            IAM-->>GW: 400/404
        else User inactive
            IAM->>DB: UPDATE user SET<br/>IsActive=true, DeactivatedAt=null
            IAM->>DB: COMMIT
            IAM-->>GW: 200 OK
            GW-->>A: 200 "Đã kích hoạt lại"
        end
    end
```

---

## 18. gRPC: Core → IAM Lookup

```mermaid
sequenceDiagram
    autonumber
    participant Core as Core Service<br/>(:5007 gRPC client)
    participant IAM as IAM Service<br/>(:50011 gRPC server)
    participant DB as PostgreSQL (iam)

    Note over Core,IAM: Khi cần lấy thông tin user để enrich response<br/>(consultation, chat, expert, ...)

    Core->>IAM: gRPC GetUserById(userId)
    IAM->>DB: SELECT user WHERE id
    alt User tồn tại
        DB-->>IAM: user data
        IAM-->>Core: GetUserResponse {<br/>id, email, fullName, role, avatar}
    else Không tìm thấy
        IAM-->>Core: NOT_FOUND
        Core->>Core: fallback → chỉ trả userId
    end

    Note over Core,IAM: Tương tự: GetUserByEmail, GetUserCount,<br/>GetExpertList, ...<br/>Tất cả qua channel HTTP/2 + protobuf,
    Note over Core,IAM: giao tiếp nội bộ giữa các microservice,<br/>KHÔNG đi qua Gateway.
```

---

## 19. Gateway: JWT → WebSocket Token

```mermaid
sequenceDiagram
    autonumber
    actor Client as Frontend (Browser/Flutter)
    participant GW as Gateway<br/>(Ocelot)
    participant IAM as IAM Service
    participant Core as Core Service<br/>(SignalR Hub)

    rect rgb(245,245,245)
        Note over Client,Core: VẤN ĐỀ
        Note over Client,Core: SignalR WebSocket KHÔNG gửi được<br/>Authorization Header (browser limitation)
        Note over Client,Core: → Gateway middleware chuyển đổi
    end

    Client->>GW: GET /hubs/chat?access_token={JWT}<br/>Upgrade: websocket
    GW->>GW: Middleware "UseJwtTokenFromQuery":<br/>đọc access_token từ query string
    alt Không có token hoặc invalid
        GW-->>Client: 401 Unauthorized
    else Có token hợp lệ
        GW->>GW: Validate JWT (issuer, audience,<br/>signature, expiry)
        GW->>GW: Attach ClaimsPrincipal vào<br/>HttpContext.User
        GW->>GW: Ghi đè Authorization header<br/>trước khi proxy xuống downstream
        GW->>Core: WebSocket forwarded tới<br/>SignalR Hub :5005
        Core->>Core: JwtBearerMiddleware nhận token<br/>(từ header đã ghi đè)
        Core->>Core: SignalR OnMessageReceived:<br/>đọc token từ query string<br/>(cho WebSocket frame đầu tiên)
        Core-->>Client: 101 Switching Protocols<br/>(WebSocket handshake complete)
        Core-->>Client: Handshake Response:<br/>{"protocol":"chatHub"}
        Note over Client,Core: Sau bước này, tất cả messages<br/>truyền qua WebSocket binary frame
    end

    Note over Client,Core: Áp dụng tương tự cho:<br/>/hubs/notification<br/>/hubs/consultation (nếu có)
```

---

# 🧩 Class Diagrams (theo từng service)

> Mỗi service có **1 class diagram riêng** thể hiện 4 layer: `API → Application → Domain → Infrastructure`.  
> Cuối cùng có **1 ERD database** tổng hợp cả 3 schema.

---

## 🟦 Class Diagram: IAM Service

```mermaid
flowchart LR
    subgraph API["API Layer"]
        AuthCtrl["AuthController<br/>POST register/login/refresh/<br/>logout/forgot/reset"]
        UsersCtrl["UsersController<br/>[Authorize]<br/>GET me/all (Admin),<br/>PUT profile, POST change-password"]
        IAMGrpc["IAMGrpcServiceImpl<br/>gRPC :50011"]
    end

    subgraph APP["Application Layer"]
        IAuth["IAuthService"]
        IUser["IUserService"]
        IEmail["IEmailService"]
        IUnitOfWork["IUnitOfWork"]
    end

    subgraph DOM["Domain Layer"]
        User["User<br/>:AuditableEntity"]
        RefreshToken["RefreshToken<br/>:BaseEntity"]
        VerificationCode["VerificationCode<br/>:BaseEntity"]
    end

    subgraph INFRA["Infrastructure Layer"]
        IAMDb["IAMDbContext<br/>(schema: iam)"]
        UserRepo["UserRepository"]
        RefreshRepo["RefreshTokenRepository"]
        VerifyRepo["VerificationCodeRepository"]
        UoW["UnitOfWork"]
    end

    DB[("PostgreSQL<br/>schema: iam")]
    SMTP["SMTP<br/>(Gmail)"]

    %% Relationships
    AuthCtrl --> IAuth
    AuthCtrl --> IUser
    UsersCtrl --> IUser
    UsersCtrl --> IAuth
    IAMGrpc --> IUser

    IAuth --> IUnitOfWork
    IAuth --> IEmail
    IUser --> IUnitOfWork
    IEmail --> SMTP

    IAuth --> User
    IAuth --> RefreshToken
    IAuth --> VerificationCode
    IUser --> User

    User --> RefreshToken
    User --> VerificationCode

    IUnitOfWork --> UoW
    UoW --> IAMDb
    UoW --> UserRepo
    UoW --> RefreshRepo
    UoW --> VerifyRepo
    UserRepo --> User
    RefreshRepo --> RefreshToken
    VerifyRepo --> VerificationCode
    IAMDb --> DB
```

---

## 🟩 Class Diagrams: Core Service (tách theo 3 nhóm nghiệp vụ)

> Vì Core Service có ~13 controllers + 11 services + 11 entities, ta tách thành **3 diagram nhỏ** theo nghiệp vụ để dễ đọc:
> - **Core 1 — Plant & Care**: quản lý cây trồng, chăm sóc, loài cây, triệu chứng
> - **Core 2 — Consultation & Expert**: tư vấn, expert, chat
> - **Core 3 — Notification & Dashboard**: thông báo realtime + dashboard thống kê

---

### 🟩 Core 1 — Plant & Care

```mermaid
flowchart LR
    subgraph API["API Layer :5005"]
        PlantsCtrl["PlantsController<br/>CRUD /api/plants"]
        SpeciesCtrl["PlantSpeciesController<br/>(GET public)"]
        CareCtrl["CareController<br/>/api/care-logs"]
        SymptomsCtrl["SymptomsController<br/>(Admin only)"]
    end

    subgraph APP["Application Layer"]
        IPlant["IPlantService"]
        ISpecies["IPlantSpeciesService"]
        ICare["ICareService"]
        IUnitOfWork["IUnitOfWork"]
    end

    subgraph DOM["Domain Layer"]
        Plant["Plant<br/>:AuditableEntity"]
        PlantSpecies["PlantSpecies"]
        CareLog["CareLog"]
        Symptom["Symptom"]
        PlantSymptom["PlantSymptom<br/>(junction)"]
    end

    subgraph INFRA["Infrastructure Layer"]
        CoreDb["CoreDbContext<br/>(schema: core)"]
        PlantRepo["PlantRepository"]
        SpeciesRepo["PlantSpeciesRepository"]
        CareRepo["CareLogRepository"]
        SymptomRepo["SymptomRepository"]
        UoW["UnitOfWork"]
    end

    DB[("PostgreSQL<br/>schema: core")]

    PlantsCtrl --> IPlant
    SpeciesCtrl --> ISpecies
    CareCtrl --> ICare
    SymptomsCtrl --> ICare

    IPlant --> IUnitOfWork
    ISpecies --> IUnitOfWork
    ICare --> IUnitOfWork

    IPlant --> Plant
    ISpecies --> PlantSpecies
    ICare --> CareLog
    ICare --> PlantSymptom
    ICare --> Symptom

    Plant --> PlantSpecies
    Plant --> CareLog
    Plant --> PlantSymptom
    PlantSymptom --> Symptom

    IUnitOfWork --> UoW
    UoW --> CoreDb
    UoW --> PlantRepo
    UoW --> SpeciesRepo
    UoW --> CareRepo
    UoW --> SymptomRepo
    PlantRepo --> Plant
    SpeciesRepo --> PlantSpecies
    CareRepo --> CareLog
    CoreDb --> DB
```

---

### 🟩 Core 2 — Consultation & Expert

```mermaid
flowchart LR
    subgraph API["API Layer :5005"]
        ConsultCtrl["ConsultationsController<br/>/api/consultations"]
        ExpertCtrl["ExpertController<br/>(Expert/Admin)"]
        ExpertsCtrl["ExpertsController"]
        ChatsCtrl["ChatsController<br/>/api/chats"]
        ChatHub["ChatHub<br/>(SignalR /hubs/chat)"]
    end

    subgraph APP["Application Layer"]
        IConsult["IConsultationService"]
        IExpert["IExpertService"]
        IChat["IChatService"]
        IIGrpc["IIAMGrpcClient"]
        INotif["INotificationService"]
        IUnitOfWork["IUnitOfWork"]
    end

    subgraph DOM["Domain Layer"]
        Consultation["ConsultationRequest"]
        ChatMsg["ChatMessage"]
        ExpertProfile["ExpertProfile"]
        ExpertRating["ExpertRating"]
    end

    subgraph INFRA["Infrastructure Layer"]
        CoreDb["CoreDbContext<br/>(schema: core)"]
        ConsultRepo["ConsultationRepository"]
        ChatRepo["ChatMessageRepository"]
        ExpertRepo["ExpertProfileRepository"]
        RatingRepo["ExpertRatingRepository"]
        UoW["UnitOfWork"]
    end

    DB[("PostgreSQL<br/>schema: core")]
    IAMgRPC["IAM Service<br/>gRPC :50011"]

    ConsultCtrl --> IConsult
    ExpertCtrl --> IConsult
    ExpertsCtrl --> IExpert
    ChatsCtrl --> IChat
    ChatHub --> IChat

    IConsult --> IUnitOfWork
    IExpert --> IUnitOfWork
    IChat --> IUnitOfWork
    IConsult --> INotif
    IChat --> INotif

    IConsult --> IIGrpc
    IExpert --> IIGrpc
    IChat --> IIGrpc

    IConsult --> Consultation
    IExpert --> ExpertProfile
    IExpert --> ExpertRating
    IChat --> ChatMsg
    IChat --> Consultation

    Consultation --> Plant[(Plant)]
    ChatMsg --> Consultation
    ExpertRating --> Consultation
    ExpertProfile --> ExpertRating

    IUnitOfWork --> UoW
    UoW --> CoreDb
    UoW --> ConsultRepo
    UoW --> ChatRepo
    UoW --> ExpertRepo
    UoW --> RatingRepo
    ConsultRepo --> Consultation
    ChatRepo --> ChatMsg
    ExpertRepo --> ExpertProfile
    RatingRepo --> ExpertRating
    CoreDb --> DB
    IIGrpc --> IAMgRPC
```

---

### 🟩 Core 3 — Notification & Dashboard

```mermaid
flowchart LR
    subgraph API["API Layer :5005"]
        NotifCtrl["NotificationsController<br/>/api/notifications"]
        AdminCtrl["AdminController<br/>(Admin)"]
        DashCtrl["DashboardController"]
        NotifHub["NotificationHub<br/>(SignalR /hubs/notification)"]
    end

    subgraph APP["Application Layer"]
        INotif["INotificationService"]
        IDash["IDashboardService"]
        IBroadcast["INotificationBroadcaster"]
        IIGrpc["IIAMGrpcClient"]
        IUnitOfWork["IUnitOfWork"]
    end

    subgraph DOM["Domain Layer"]
        Notification["Notification"]
        UserNotifSet["UserNotificationSetting"]
    end

    subgraph INFRA["Infrastructure Layer"]
        CoreDb["CoreDbContext<br/>(schema: core)"]
        NotifRepo["NotificationRepository"]
        UoW["UnitOfWork"]
    end

    DB[("PostgreSQL<br/>schema: core")]
    IAMgRPC["IAM Service<br/>gRPC :50011"]

    NotifCtrl --> INotif
    AdminCtrl --> IDash
    DashCtrl --> IDash
    NotifHub -.uses.-> IBroadcast

    INotif --> IUnitOfWork
    IDash --> IUnitOfWork
    INotif --> IBroadcast
    IDash --> IIGrpc

    INotif --> Notification
    INotif --> UserNotifSet

    IUnitOfWork --> UoW
    UoW --> CoreDb
    UoW --> NotifRepo
    NotifRepo --> Notification
    CoreDb --> DB
    IIGrpc --> IAMgRPC
```

---

## 🟨 Class Diagram: AI Service

```mermaid
flowchart LR
    subgraph API["API Layer :5006"]
        AICtrl["AIAssistantController<br/>POST /api/ai-assistant/chat<br/>DELETE /api/ai-assistant/chat/clear"]
    end

    subgraph APP["Application Layer"]
        IAI["IAIAssistantService"]
        IUnitOfWork["IUnitOfWork"]
    end

    subgraph DOM["Domain Layer"]
        ChatHistory["ChatHistory<br/>:AuditableEntity"]
    end

    subgraph INFRA["Infrastructure Layer"]
        AIDb["AIDbContext<br/>(schema: ai)"]
        ChatHistRepo["ChatHistoryRepository"]
        UoW["UnitOfWork"]
    end

    DB[("PostgreSQL<br/>schema: ai")]
    Ollama["Ollama LLM<br/>llama3.2"]

    %% Relationships
    AICtrl --> IAI
    IAI --> IUnitOfWork
    IAI --> Ollama
    IAI --> ChatHistory

    IUnitOfWork --> UoW
    UoW --> AIDb
    UoW --> ChatHistRepo
    ChatHistRepo --> ChatHistory
    AIDb --> DB
```

---

## 🟪 Class Diagram: Gateway Service

```mermaid
flowchart LR
    subgraph API["API Layer :52020"]
        GatewayCtrl["GatewayController<br/>GET /api/health<br/>GET /api/test<br/>GET /api/routes"]
        Ocelot["Ocelot Middleware<br/>(route config:<br/>ocelot.json / ocelot.local.json)"]
        JWT2Query["Middleware:<br/>JWT → ?access_token=<br/>(cho WebSocket)"]
    end

    subgraph INFRA["Infrastructure Layer"]
        GWService["GatewayService<br/>(IGatewayService)"]
        GWResponse["GatewayResponse"]
        HttpClients["HttpClientFactory<br/>iam-service :5004<br/>core-service :5005<br/>ai-service :5006"]
    end

    subgraph DOM["Domain Layer"]
        GWDomain["PlantCare.Gateway.Domain<br/>(placeholder)"]
    end

    subgraph APP["Application Layer"]
        GWApp["PlantCare.Gateway.Application<br/>(placeholder)"]
    end

    Nginx["Nginx<br/>(nginx.conf<br/>fallback route)"]

    %% Flow
    Client["Client"] --> Nginx
    Nginx --> GatewayCtrl
    Client -.direct.-> GatewayCtrl
    GatewayCtrl --> Ocelot
    Ocelot --> JWT2Query
    JWT2Query --> GWService
    GWService --> GWResponse
    GWService --> HttpClients
    HttpClients --> IAM[("IAM :5004")]
    HttpClients --> Core[("Core :5005")]
    HttpClients --> AI[("AI :5006")]
    HttpClients --> WSChat[("WS /hubs/chat")]
    HttpClients --> WSNotif[("WS /hubs/notification")]
```

---

## 🗄️ Entity-Relationship Diagram (Database)

> Database duy nhất `plantcare` chia **3 schema**: `iam`, `core`, `ai`.

```mermaid
flowchart LR
    subgraph IAM_SCHEMA["Schema: iam"]
        Users["Users<br/>PK: Id<br/>FullName, Email(UQ),<br/>PasswordHash, AvatarUrl,<br/>IsActive, Role,<br/>CreatedAt, UpdatedAt"]
        RefreshTokens["RefreshTokens<br/>PK: Id<br/>UserId(FK), Token(UQ),<br/>ExpiredAt, IsRevoked,<br/>CreatedAt"]
        VerificationCodes["VerificationCodes<br/>PK: Id<br/>UserId(FK), Code,<br/>Type, ExpiredAt,<br/>IsUsed, FailedAttempts,<br/>LockedUntil"]
        Users -- "1..* RefreshTokens" --> RefreshTokens
        Users -- "1..* VerificationCodes" --> VerificationCodes
    end

    subgraph CORE_SCHEMA["Schema: core"]
        Plants["Plants<br/>PK: Id<br/>UserId, SpeciesId?,<br/>PlantName, Location,<br/>AcquiredDate,<br/>LastWateredAt,<br/>LastFertilizedAt,<br/>NextWateringAt,<br/>ImageUrl, Notes,<br/>IsDeleted"]
        PlantSpecies["PlantSpecies<br/>PK: Id<br/>SpeciesName, ScientificName,<br/>RecommendedWaterIntervalDays,<br/>RecommendedLightLevel,<br/>Description, CareInstructions"]
        CareLogs["CareLogs<br/>PK: Id<br/>PlantId(FK), ActionType,<br/>Notes, ActionDate"]
        Symptoms["Symptoms<br/>PK: Id<br/>SymptomName, Description"]
        PlantSymptoms["PlantSymptoms<br/>PK: Id<br/>PlantId(FK), SymptomId(FK),<br/>SeverityLevel, Notes,<br/>RecordedAt"]
        Consultations["ConsultationRequests<br/>PK: Id<br/>UserId, ExpertId?,<br/>PlantId(FK), Subject,<br/>Description, ExpertNotes,<br/>Recommendations, Status,<br/>Severity, ResolvedAt"]
        ChatMessages["ChatMessages<br/>PK: Id<br/>ConsultationRequestId(FK),<br/>SenderId, Content,<br/>AttachmentUrl, IsRead,<br/>CreatedAt"]
        ExpertProfiles["ExpertProfiles<br/>PK: Id<br/>UserId(UQ),<br/>Description, Specialization,<br/>AverageRating, RatingCount"]
        ExpertRatings["ExpertRatings<br/>PK: Id<br/>ConsultationRequestId(UQ),<br/>UserId, ExpertId,<br/>RatingScore, Comment"]
        Notifications["Notifications<br/>PK: Id<br/>UserId, SenderId?,<br/>Title, Message,<br/>NotificationType?, Link,<br/>RelatedEntityType,<br/>RelatedEntityId,<br/>IsRead, CreatedAt, ReadAt"]
        UserNotifSettings["UserNotificationSettings<br/>PK: Id<br/>UserId, NotificationType,<br/>IsEnabled"]

        PlantSpecies -- "1..* Plants" --> Plants
        Plants -- "1..* CareLogs" --> CareLogs
        Plants -- "1..* PlantSymptoms" --> PlantSymptoms
        Symptoms -- "1..* PlantSymptoms" --> PlantSymptoms
        Plants -- "1..* Consultations" --> Consultations
        Consultations -- "1..* ChatMessages" --> ChatMessages
        Consultations -- "1..1 ExpertRatings" --> ExpertRatings
        Users -. "logical FK<br/>(via gRPC)" .-> ExpertProfiles
        Users -. "logical FK<br/>(via gRPC)" .-> Consultations
        Users -. "logical FK<br/>(via gRPC)" .-> Notifications
    end

    subgraph AI_SCHEMA["Schema: ai"]
        ChatHistories["ChatHistories<br/>PK: Id<br/>UserId, Role,<br/>Content, CreatedAt"]
    end

    Users -. "logical FK<br/>(via gRPC)" .-> ChatHistories
```

---

## 🔑 Legend & Notes

| Ký hiệu | Ý nghĩa |
|---|---|
| `PK` | Primary Key |
| `FK` | Foreign Key (thực sự trong DB) |
| `UQ` | Unique constraint |
| **Mũi tên liền (`-->`)** | Quan hệ thực (FK hoặc dependency) |
| **Mũi tên nét đứt (`-.->`)** | Quan hệ logical (qua gRPC, không có FK thật) |
| `:52020 / :5004 / :5005 / :5006` | Port mapping |
| `🔔` | Notification realtime (SignalR) |
| `rect rgb()` | Khối nhóm logic trong sequence diagram |

---

## ⚙️ Lưu ý khi xem Preview

### VSCode
Cài extension: **Markdown Preview Mermaid Support** (`bierner.markdown-mermaid`) hoặc **Mermaid Markdown Syntax Highlighting** (`tomkh两项.markdown-mermaid`).  
Mở preview bằng `Ctrl+Shift+V`.

### GitHub
Commit & push file `.md` lên repo — GitHub tự động render Mermaid trong tab **Preview**.

### Nếu sơ đồ không hiển thị
1. Kiểm tra extension đã bật.
2. Mở file bằng VSCode → `Ctrl+Shift+P` → "Markdown: Open Preview to the Side".
3. Nếu vẫn lỗi, có thể copy nội dung Mermaid vào [mermaid.live](https://mermaid.live) để xem trực tiếp.