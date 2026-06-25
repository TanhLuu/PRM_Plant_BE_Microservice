# 🌱 PlantCare API Documentation

## Mục lục

1. [Tổng quan kiến trúc](#tổng-quan-kiến-trúc)
2. [API Endpoints](#api-endpoints)
   - [Authentication](#authentication)
   - [Plants](#plants)
   - [Consultations](#consultations)
   - [Notifications](#notifications)
   - [Expert](#expert)
   - [Chat](#chat)
3. [SignalR Hubs](#signalr-hubs)
4. [Luồng hoạt động](#luồng-hoạt-động)
5. [Cấu trúc Database](#cấu-trúc-database)

---

## Tổng quan kiến trúc

```
┌─────────────────────────────────────────────────────────────────────┐
│                           CLIENTS                                      │
├─────────────────────────────────────────────────────────────────────┤
│  Plant_FE (Flutter)          │  Plant_FE_Web (Next.js)               │
│  - User App (Mobile)         │  - Admin/Expert Dashboard              │
│  - SignalR Client           │  - SignalR Client                     │
└────────────────┬────────────┴────────────────┬───────────────────────┘
                 │                             │
                 │ HTTP/REST                   │ HTTP/REST
                 │ WebSocket                  │ WebSocket
                 ▼                             ▼
┌─────────────────────────────────────────────────────────────────────┐
│                        API GATEWAY                                    │
│                    (PlantCare.Gateway)                                │
│                   localhost:52020                                     │
└────────────────┬────────────────────────────────────────────────────┘
                 │
                 ▼
┌─────────────────────────────────────────────────────────────────────┐
│                    CORE SERVICE                                       │
│               (PlantCare.Core.Api)                                    │
│                  localhost:5005 (REST) / 5007 (gRPC)                   │
│                                                                      │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐                 │
│  │ Controllers │  │   Hubs      │  │  Services   │                 │
│  │  - Plants   │  │  - ChatHub  │  │  - Plant   │                 │
│  │  - Consult  │  │  - NotifHub │  │  - Consult  │                 │
│  │  - Notif   │  │             │  │  - Notif    │                 │
│  │  - Expert  │  │             │  │  - Chat     │                 │
│  └─────────────┘  └─────────────┘  └─────────────┘                 │
│                           │                                          │
│                           ▼                                          │
│                    ┌─────────────┐                                    │
│                    │ PostgreSQL  │                                    │
│                    │   (core)   │                                    │
│                    └─────────────┘                                    │
└─────────────────────────────────────────────────────────────────────┘
                 │
                 │ gRPC :5007
                 ▼
┌─────────────────────────────────────────────────────────────────────┐
│                     IAM SERVICE                                       │
│                (PlantCare.IAM.Api)                                    │
│                  localhost:5004 (REST) / 50011 (gRPC)                 │
│                                                                      │
│  - User Management                                                  │
│  - JWT Token Generation                                              │
│  - Role-based Access                                                 │
└─────────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────────┐
│                      AI SERVICE                                       │
│                 (PlantCare.AI.Api)                                    │
│                    localhost:5006                                     │
│                                                                      │
│  - Ollama LLM Integration                                            │
│  - Plant Analysis                                                    │
│  - Chatbot                                                          │
└─────────────────────────────────────────────────────────────────────┘
```

---

## API Endpoints

### Authentication

#### POST /api/auth/login
**Mô tả:** Đăng nhập và nhận JWT token

**Request:**
```json
{
  "email": "user@example.com",
  "password": "password123"
}
```

**Response (200):**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "user": {
    "id": 1,
    "email": "user@example.com",
    "fullName": "Nguyen Van A",
    "role": "user"
  }
}
```

**Errors:**
- `401 Unauthorized` - Sai email/password

---

#### POST /api/auth/refresh
**Mô tả:** Refresh JWT token

**Headers:**
```
Authorization: Bearer {refreshToken}
```

**Response (200):**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
}
```

---

#### GET /api/users/me
**Mô tả:** Lấy thông tin user hiện tại

**Headers:**
```
Authorization: Bearer {accessToken}
```

**Response (200):**
```json
{
  "id": 1,
  "email": "user@example.com",
  "fullName": "Nguyen Van A",
  "role": "user"
}
```

---

### Plants

#### GET /api/plants
**Mô tả:** Lấy danh sách cây của user

**Headers:**
```
Authorization: Bearer {accessToken}
```

**Query Parameters:**
- `userId` (optional) - Lọc theo user (Admin/Expert)

**Response (200):**
```json
[
  {
    "id": 1,
    "name": "Cây Xương Rồng",
    "speciesId": 5,
    "speciesName": "Cactaceae",
    "userId": 1,
    "location": "Phòng khách",
    "imageUrl": "https://example.com/plant.jpg",
    "wateringFrequencyDays": 7,
    "fertilizingFrequencyDays": 30,
    "lastWateredAt": "2024-01-15T10:30:00Z",
    "lastFertilizedAt": "2024-01-01T10:30:00Z",
    "createdAt": "2024-01-01T00:00:00Z"
  }
]
```

---

#### GET /api/plants/{id}
**Mô tả:** Lấy chi tiết cây

**Response (200):**
```json
{
  "id": 1,
  "name": "Cây Xương Rồng",
  "speciesId": 5,
  "speciesName": "Cactaceae",
  "userId": 1,
  "userName": "Nguyen Van A",
  "location": "Phòng khách",
  "imageUrl": "https://example.com/plant.jpg",
  "wateringFrequencyDays": 7,
  "fertilizingFrequencyDays": 30,
  "lastWateredAt": "2024-01-15T10:30:00Z",
  "lastFertilizedAt": "2024-01-01T10:30:00Z",
  "createdAt": "2024-01-01T00:00:00Z",
  "careLogs": [
    {
      "id": 1,
      "type": "Water",
      "performedAt": "2024-01-15T10:30:00Z"
    }
  ],
  "symptoms": [
    {
      "id": 1,
      "symptomName": "Vàng lá",
      "recordedAt": "2024-01-10T10:00:00Z"
    }
  ]
}
```

---

#### POST /api/plants
**Mô tả:** Tạo cây mới

**Request:**
```json
{
  "name": "Cây Bàng",
  "speciesId": 3,
  "location": "Sân vườn",
  "wateringFrequencyDays": 3,
  "fertilizingFrequencyDays": 14
}
```

**Response (201):**
```json
{
  "id": 2,
  "name": "Cây Bàng",
  "speciesId": 3,
  "userId": 1,
  "createdAt": "2024-01-20T00:00:00Z"
}
```

---

#### PUT /api/plants/{id}
**Mô tả:** Cập nhật thông tin cây

**Request:**
```json
{
  "name": "Cây Bàng Mới",
  "location": "Bãi cỏ",
  "wateringFrequencyDays": 2
}
```

---

#### DELETE /api/plants/{id}
**Mô tả:** Xóa cây

**Response (204):** No Content

---

### Consultations

#### GET /api/consultations
**Mô tả:** Lấy danh sách yêu cầu tư vấn

**Headers:**
```
Authorization: Bearer {accessToken}
```

**Query Parameters:**
- `userId` (optional) - Lọc theo user
- `expertId` (optional) - Lọc theo expert
- `status` (optional) - Lọc theo trạng thái (Pending, InProgress, Resolved, Cancelled)

**Response (200):**
```json
[
  {
    "id": 1,
    "userId": 1,
    "userName": "Nguyen Van A",
    "plantId": 1,
    "plantName": "Cây Xương Rồng",
    "expertId": 2,
    "expertName": "Dr. Plant",
    "subject": "Cây bị vàng lá",
    "description": "Lá cây chuyển sang màu vàng từ 3 ngày trước",
    "status": "Pending",
    "severity": "Medium",
    "createdAt": "2024-01-15T10:00:00Z"
  }
]
```

---

#### GET /api/consultations/{id}
**Mô tả:** Lấy chi tiết yêu cầu tư vấn

**Response (200):**
```json
{
  "id": 1,
  "userId": 1,
  "userName": "Nguyen Van A",
  "plantId": 1,
  "plantName": "Cây Xương Rồng",
  "expertId": 2,
  "expertName": "Dr. Plant",
  "subject": "Cây bị vàng lá",
  "description": "Lá cây chuyển sang màu vàng từ 3 ngày trước",
  "expertNotes": "Cây thiếu nước, cần tưới nhiều hơn",
  "recommendations": "Tưới nước 2 lần/tuần, bón phân tháng 1 lần",
  "status": "Resolved",
  "severity": "Medium",
  "createdAt": "2024-01-15T10:00:00Z",
  "resolvedAt": "2024-01-16T14:00:00Z"
}
```

---

#### POST /api/consultations
**Mô tả:** Tạo yêu cầu tư vấn mới

**Request:**
```json
{
  "plantId": 1,
  "subject": "Cây bị vàng lá",
  "description": "Lá cây chuyển sang màu vàng từ 3 ngày trước, không rụng",
  "severity": "Medium"
}
```

**Response (201):**
```json
{
  "id": 2,
  "userId": 1,
  "plantId": 1,
  "subject": "Cây bị vàng lá",
  "status": "Pending",
  "createdAt": "2024-01-20T10:00:00Z"
}
```

---

### Notifications

#### GET /api/notifications
**Mô tả:** Lấy tất cả thông báo của user

**Headers:**
```
Authorization: Bearer {accessToken}
```

**Response (200):**
```json
[
  {
    "id": 1,
    "userId": 1,
    "senderId": 2,
    "title": "Tư vấn đã được chấp nhận",
    "message": "Chuyên gia Dr. Plant đã chấp nhận yêu cầu tư vấn của bạn",
    "notificationType": "ConsultationResponse",
    "link": "/consultations/1",
    "isRead": false,
    "createdAt": "2024-01-16T09:00:00Z"
  },
  {
    "id": 2,
    "userId": 1,
    "title": "Nhắc nhở tưới cây",
    "message": "Đã đến lúc tưới nước cho cây Xương Rồng",
    "notificationType": "WateringReminder",
    "isRead": true,
    "createdAt": "2024-01-15T08:00:00Z"
  }
]
```

---

#### GET /api/notifications/unread
**Mô tả:** Lấy thông báo chưa đọc

**Response (200):** Mảng các notification có `isRead: false`

---

#### GET /api/notifications/unread/count
**Mô tả:** Đếm thông báo chưa đọc

**Response (200):**
```json
{
  "result": 3
}
```

---

#### PUT /api/notifications/{id}/read
**Mô tả:** Đánh dấu đã đọc

**Response (204):** No Content

---

#### PUT /api/notifications/read-all
**Mô tả:** Đánh dấu tất cả đã đọc

**Response (204):** No Content

---

#### DELETE /api/notifications/{id}
**Mô tả:** Xóa thông báo

**Response (204):** No Content

---

#### DELETE /api/notifications
**Mô tả:** Xóa tất cả thông báo

**Response (204):** No Content

---

### Expert

#### GET /api/expert/requests
**Mô tả:** Lấy danh sách yêu cầu chờ xử lý (cho Expert)

**Headers:**
```
Authorization: Bearer {accessToken} (role: expert hoặc admin)
```

**Response (200):**
```json
[
  {
    "id": 1,
    "userId": 1,
    "userName": "Nguyen Van A",
    "plantId": 1,
    "plantName": "Cây Xương Rồng",
    "subject": "Cây bị vàng lá",
    "description": "Lá cây chuyển sang màu vàng từ 3 ngày trước",
    "status": "Pending",
    "severity": "Medium",
    "createdAt": "2024-01-15T10:00:00Z"
  }
]
```

---

#### POST /api/expert/{id}/accept
**Mô tả:** Expert chấp nhận yêu cầu tư vấn

**Headers:**
```
Authorization: Bearer {accessToken} (role: expert hoặc admin)
```

**Response (200):**
```json
{
  "id": 1,
  "expertId": 2,
  "status": "InProgress",
  "acceptedAt": "2024-01-16T09:00:00Z"
}
```

**Side Effects:**
- Tạo notification cho user về việc yêu cầu được chấp nhận
- Tạo notification channel/room cho chat

---

#### POST /api/expert/{id}/complete
**Mô tả:** Expert hoàn thành yêu cầu tư vấn

**Headers:**
```
Authorization: Bearer {accessToken} (role: expert hoặc admin)
```

**Request:**
```json
{
  "expertNotes": "Cây thiếu nước, cần tưới nhiều hơn",
  "recommendations": "Tưới nước 2 lần/tuần, bón phân tháng 1 lần"
}
```

**Response (200):**
```json
{
  "id": 1,
  "status": "Resolved",
  "resolvedAt": "2024-01-16T14:00:00Z"
}
```

**Side Effects:**
- Tạo notification cho user về việc tư vấn hoàn thành

---

### Chat

#### GET /api/chats/{consultationId}/messages
**Mô tả:** Lấy lịch sử tin nhắn

**Headers:**
```
Authorization: Bearer {accessToken}
```

**Response (200):**
```json
[
  {
    "id": 1,
    "consultationId": 1,
    "senderId": 1,
    "senderName": "Nguyen Van A",
    "content": "Cây tôi bị vàng lá",
    "attachmentUrl": null,
    "sentAt": "2024-01-16T09:30:00Z"
  },
  {
    "id": 2,
    "consultationId": 1,
    "senderId": 2,
    "senderName": "Dr. Plant",
    "content": "Bạn tưới cây bao lâu một lần?",
    "attachmentUrl": null,
    "sentAt": "2024-01-16T09:35:00Z"
  }
]
```

---

## SignalR Hubs

### ChatHub

**Endpoint:** `/hubs/chat`

**Kết nối:**
```
ws://localhost:52020/hubs/chat?access_token={JWT}
```

**Methods:**

#### JoinConsultation(consultationId)
Tham gia phòng chat của phiên tư vấn

```javascript
connection.invoke("JoinConsultation", consultationId);
```

#### LeaveConsultation(consultationId)
Rời phòng chat

```javascript
connection.invoke("LeaveConsultation", consultationId);
```

#### SendMessage(consultationId, { content, attachmentUrl })
Gửi tin nhắn

```javascript
connection.invoke("SendMessage", consultationId, {
  content: "Cây tôi bị vàng lá",
  attachmentUrl: null
});
```

**Events:**

#### ReceiveMessage
Nhận tin nhắn mới

```javascript
connection.on("ReceiveMessage", (message) => {
  console.log("New message:", message);
  // {
  //   id: 3,
  //   consultationId: 1,
  //   senderId: 2,
  //   senderName: "Dr. Plant",
  //   content: "Bạn nên tưới nhiều hơn",
  //   sentAt: "2024-01-16T09:40:00Z"
  // }
});
```

---

### NotificationHub

**Endpoint:** `/hubs/notification`

**Kết nối:**
```
ws://localhost:52020/hubs/notification?access_token={JWT}
```

**Auto Join:** Hub tự động join user vào group `user_{userId}` khi kết nối

**Events:**

#### ReceiveNotification
Nhận thông báo mới

```javascript
connection.on("ReceiveNotification", (notification) => {
  console.log("New notification:", notification);
  // {
  //   id: 5,
  //   userId: 1,
  //   title: "Tư vấn đã được chấp nhận",
  //   message: "Chuyên gia Dr. Plant đã chấp nhận yêu cầu",
  //   notificationType: "ConsultationResponse",
  //   link: "/consultations/1",
  //   isRead: false,
  //   createdAt: "2024-01-16T09:00:00Z"
  // }
});
```

---

## Luồng hoạt động

### 1. Luồng Đăng nhập

```
┌─────────┐                    ┌─────────┐                    ┌─────────┐
│  User  │                    │ Gateway │                    │  IAM    │
└───┬─────┘                    └───┬─────┘                    └───┬─────┘
    │                              │                              │
    │ POST /api/auth/login         │                              │
    │─────────────────────────────▶                              │
    │                              │                              │
    │                              │ gRPC GetToken                │
    │                              │─────────────────────────────▶│
    │                              │                              │
    │                              │◀─────────────────────────────│
    │                              │   JWT Tokens                 │
    │◀─────────────────────────────│                              │
    │   { accessToken, user }     │                              │
    │                              │                              │
```

---

### 2. Luồng Tạo Yêu cầu Tư vấn (User)

```
┌─────────┐                    ┌─────────┐                    ┌─────────┐
│  User   │                    │  Core    │                    │   DB    │
│ (FE)    │                    │   Api    │                    │         │
└───┬─────┘                    └───┬─────┘                    └───┬─────┘
    │                              │                              │
    │ POST /api/consultations     │                              │
    │─────────────────────────────▶                              │
    │                              │                              │
    │                              │ INSERT Consultation          │
    │                              │─────────────────────────────▶│
    │                              │◀─────────────────────────────│
    │                              │                              │
    │◀─────────────────────────────│ 201 Created                │
    │   { consultationId }         │                              │
    │                              │                              │
```

---

### 3. Luồng Expert Chấp nhận Yêu cầu

```
┌──────────┐              ┌─────────┐              ┌─────────┐              ┌─────────┐
│  Expert  │              │  Core    │              │   DB    │              │  User   │
│ (FE_Web) │              │   Api    │              │         │              │  (FE)   │
└────┬─────┘              └────┬─────┘              └────┬─────┘              └────┬─────┘
     │                         │                         │                         │
     │ POST /expert/1/accept  │                         │                         │
     │────────────────────────▶                         │                         │
     │                         │                         │                         │
     │                         │ UPDATE consultation    │                         │
     │                         │ status = InProgress   │                         │
     │                         │────────────────────────▶                         │
     │                         │◀────────────────────────│                         │
     │                         │                         │                         │
     │                         │ INSERT notification     │                         │
     │                         │────────────────────────▶                         │
     │                         │◀────────────────────────│                         │
     │                         │                         │                         │
     │                         │ ┌───────────────────────┴────────┐              │
     │                         │ │ SignalR Broadcast              │              │
     │                         │ │ Group: user_1                 │              │
     │                         │ │ Event: ReceiveNotification     │              │
     │                         │ └───────────────────────┬────────┘              │
     │                         │                         │         WebSocket    │
     │                         │                         │◀──────────────────────│
     │                         │                         │   Notification       │
     │◀────────────────────────│ 200 OK                 │                         │
     │   { status: InProgress }│                         │                         │
     │                         │                         │                         │
```

---

### 4. Luồng Chat Real-time

```
┌──────────┐              ┌─────────┐              ┌─────────┐              ┌──────────┐
│  Expert  │              │  Core    │              │   DB    │              │   User   │
│ (FE_Web) │              │   Api    │              │         │              │  (FE)    │
└────┬─────┘              └────┬─────┘              └────┬─────┘              └────┬─────┘
     │                         │                         │                         │
     │ SignalR:                │                         │                         │
     │ SendMessage(1, msg)   │                         │                         │
     │────────────────────────▶                         │                         │
     │                         │                         │                         │
     │                         │ INSERT chat_message    │                         │
     │                         │────────────────────────▶                         │
     │                         │◀────────────────────────│                         │
     │                         │                         │                         │
     │                         │ ┌───────────────────────┴────────┐              │
     │                         │ │ SignalR Broadcast              │              │
     │                         │ │ Group: consultation_1          │              │
     │                         │ │ Event: ReceiveMessage         │              │
     │                         │ └───────────────────────┬────────┘              │
     │                         │                         │         WebSocket    │
     │                         │                         │◀──────────────────────│
     │                         │                         │   New Message         │
     │                         │                         │                         │
     │◀────────────────────────│                         │                         │
     │   SignalR: ReceiveMsg  │                         │                         │
     │                         │                         │                         │
```

---

### 5. Luồng Hoàn thành Tư vấn

```
┌──────────┐              ┌─────────┐              ┌─────────┐              ┌─────────┐
│  Expert  │              │  Core    │              │   DB    │              │  User   │
│ (FE_Web) │              │   Api    │              │         │              │  (FE)   │
└────┬─────┘              └────┬─────┘              └────┬─────┘              └────┬─────┘
     │                         │                         │                         │
     │ POST /expert/1/complete│                         │                         │
     │ { notes, recs }       │                         │                         │
     │────────────────────────▶                         │                         │
     │                         │                         │                         │
     │                         │ UPDATE consultation    │                         │
     │                         │ status = Resolved     │                         │
     │                         │────────────────────────▶                         │
     │                         │◀────────────────────────│                         │
     │                         │                         │                         │
     │                         │ INSERT notification     │                         │
     │                         │ (type: Consultation)   │                         │
     │                         │────────────────────────▶                         │
     │                         │◀────────────────────────│                         │
     │                         │                         │                         │
     │                         │ SignalR Broadcast       │                         │
     │                         │ user_1 → ReceiveNotif  │                         │
     │                         │◀──────────────────────────────────────────────│
     │                         │                         │                         │
     │◀────────────────────────│ 200 OK                │                         │
     │   { status: Resolved } │                         │                         │
     │                         │                         │                         │
```

---

## Cấu trúc Database

### Tables

#### Users
```sql
CREATE TABLE Users (
    Id INTEGER PRIMARY KEY,
    Email TEXT UNIQUE NOT NULL,
    PasswordHash TEXT NOT NULL,
    FullName TEXT NOT NULL,
    Role TEXT NOT NULL,  -- user, expert, admin
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT
);
```

#### Plants
```sql
CREATE TABLE Plants (
    Id INTEGER PRIMARY KEY,
    UserId INTEGER NOT NULL,
    SpeciesId INTEGER,
    Name TEXT NOT NULL,
    Location TEXT,
    ImageUrl TEXT,
    WateringFrequencyDays INTEGER,
    FertilizingFrequencyDays INTEGER,
    LastWateredAt TEXT,
    LastFertilizedAt TEXT,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    FOREIGN KEY (UserId) REFERENCES Users(Id)
);
```

#### ConsultationRequests
```sql
CREATE TABLE ConsultationRequests (
    Id INTEGER PRIMARY KEY,
    UserId INTEGER NOT NULL,
    PlantId INTEGER NOT NULL,
    ExpertId INTEGER,
    Subject TEXT NOT NULL,
    Description TEXT,
    ExpertNotes TEXT,
    Recommendations TEXT,
    Status TEXT NOT NULL,  -- Pending, InProgress, Resolved, Cancelled
    Severity TEXT,  -- Low, Medium, High
    CreatedAt TEXT NOT NULL,
    ResolvedAt TEXT,
    FOREIGN KEY (UserId) REFERENCES Users(Id),
    FOREIGN KEY (PlantId) REFERENCES Plants(Id)
);
```

#### Notifications
```sql
CREATE TABLE Notifications (
    Id INTEGER PRIMARY KEY,
    UserId INTEGER NOT NULL,
    SenderId INTEGER,
    Title TEXT NOT NULL,
    Message TEXT,
    NotificationType TEXT,  -- WateringReminder, FertilizingReminder, ConsultationResponse, AIAnalysisComplete, ExpertAdvice, System
    Link TEXT,
    IsRead INTEGER NOT NULL DEFAULT 0,
    RelatedEntityType TEXT,
    RelatedEntityId INTEGER,
    CreatedAt TEXT NOT NULL,
    ReadAt TEXT,
    FOREIGN KEY (UserId) REFERENCES Users(Id)
);
```

#### ChatMessages
```sql
CREATE TABLE ChatMessages (
    Id INTEGER PRIMARY KEY,
    ConsultationId INTEGER NOT NULL,
    SenderId INTEGER NOT NULL,
    Content TEXT,
    AttachmentUrl TEXT,
    SentAt TEXT NOT NULL,
    FOREIGN KEY (ConsultationId) REFERENCES ConsultationRequests(Id),
    FOREIGN KEY (SenderId) REFERENCES Users(Id)
);
```

---

## Cách Test

### 1. Chạy Backend
```bash
cd Plant_BE_Microservice/Core_Service
dotnet run --project PlantCare.Core.Api
# API chạy tại http://localhost:52020
```

### 2. Test API bằng cURL

#### Đăng nhập
```bash
curl -X POST http://localhost:52020/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"user@test.com","password":"password"}'
```

#### Tạo yêu cầu tư vấn
```bash
curl -X POST http://localhost:52020/api/consultations \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer {token}" \
  -d '{"plantId":1,"subject":"Help","description":"My plant is sick","severity":"Medium"}'
```

### 3. Test SignalR bằng Postman

1. Tạo WebSocket request đến `ws://localhost:52020/hubs/notification?access_token={JWT}`
2. Gửi message "1" để trigger OnConnectedAsync
3. Expert accept consultation → notification sẽ xuất hiện

---

## Lưu ý quan trọng

1. **JWT Token:** Tất cả API (trừ login) đều cần Authorization header
2. **SignalR:** Dùng query string `?access_token={JWT}` thay vì header
3. **Roles:**
   - `user` - Người dùng thường (Plant_FE)
   - `expert` - Chuyên gia tư vấn (Plant_FE_Web)
   - `admin` - Quản trị viên (Plant_FE_Web)
4. **Notifications:** Tự động được tạo khi:
   - Expert accept consultation
   - Expert complete consultation
   - Có tin nhắn chat mới

---

## Ports

| Service | HTTP (REST) | gRPC Internal |
|---------|-------------|---------------|
| Gateway | 52020 | - |
| Core API | 5005 | 5007 |
| IAM Service | 5004 | 50011 |
| AI Service | 5006 | 5006 |
