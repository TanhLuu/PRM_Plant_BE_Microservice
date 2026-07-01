# PlantCare Microservices - Class Diagrams

---

## 1. System Architecture Overview

```mermaid
graph TB
    Client["🌐 Client/Frontend"]
    
    subgraph "API Gateway Layer"
        Gateway["🔀 Gateway Service<br/>Ocelot API Gateway<br/>Port: 52020"]
    end
    
    subgraph "Microservices"
        IAM["🔐 IAM Service<br/>Authentication & Users<br/>Port: 5004"]
        Core["🌱 Core Service<br/>Plant Management<br/>Port: 5005"]
        AI["🤖 AI Service<br/>AI Chat Assistant<br/>Port: 5006"]
    end
    
    subgraph "External Services"
        DB["🗄️ PostgreSQL<br/>plantcare DB"]
        EmailService["📧 Email Service<br/>SMTP"]
    end
    
    Client -->|HTTP/WebSocket| Gateway
    Gateway -->|Route /auth| IAM
    Gateway -->|Route /api| Core
    Gateway -->|Route /ai| AI
    
    IAM -->|gRPC| Core
    Core -->|gRPC| AI
    
    IAM --> DB
    Core --> DB
    AI --> DB
    
    IAM --> EmailService

    style Gateway fill:#FFA500
    style IAM fill:#4169E1
    style Core fill:#228B22
    style AI fill:#8B008B
    style DB fill:#696969
```

---

## 2. IAM Service (Authentication & User Management)

### Domain Layer
```mermaid
classDiagram
    class User {
        +Guid Id
        +string Email
        +string PasswordHash
        +string? PhoneNumber
        +string? FullName
        +bool IsEmailVerified
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +Validate() bool
        +SetPassword(string password)
    }
    
    class RefreshToken {
        +Guid Id
        +Guid UserId
        +string Token
        +DateTime ExpiryDate
        +bool IsRevoked
        +User User
    }
    
    class VerificationCode {
        +Guid Id
        +Guid UserId
        +string Code
        +string Purpose
        +DateTime ExpiryDate
        +bool IsUsed
        +User User
    }
    
    User "1" --> "*" RefreshToken
    User "1" --> "*" VerificationCode
```

### Application Layer
```mermaid
classDiagram
    class AuthService {
        -IUserRepository userRepository
        -IEmailService emailService
        -IJwtTokenGenerator jwtTokenGenerator
        +Register(RegisterRequest) Task&lt;AuthResponse&gt;
        +Login(LoginRequest) Task&lt;AuthResponse&gt;
        +RefreshToken(string) Task&lt;AuthResponse&gt;
        +VerifyEmail(VerifyEmailRequest) Task&lt;bool&gt;
        +SendVerificationCode(string email) Task&lt;void&gt;
    }
    
    class UserService {
        -IUserRepository userRepository
        +GetUserById(Guid) Task&lt;UserDto&gt;
        +GetUserByEmail(string) Task&lt;UserDto&gt;
        +UpdateProfile(UpdateProfileRequest) Task&lt;UserDto&gt;
        +ChangePassword(ChangePasswordRequest) Task&lt;bool&gt;
    }
    
    class EmailService {
        -IEmailProvider emailProvider
        +SendVerificationEmail(string email, string code) Task&lt;void&gt;
        +SendPasswordResetEmail(string email, string token) Task&lt;void&gt;
    }
    
    class DTOs {
        RegisterRequest
        LoginRequest
        AuthResponse
        UserDto
        VerifyEmailRequest
    }
```

### API Layer
```mermaid
classDiagram
    class AuthController {
        -IAuthService authService
        +Register(RegisterRequest) Task&lt;IActionResult&gt;
        +Login(LoginRequest) Task&lt;IActionResult&gt;
        +RefreshToken(RefreshTokenRequest) Task&lt;IActionResult&gt;
        +VerifyEmail(VerifyEmailRequest) Task&lt;IActionResult&gt;
    }
    
    class UsersController {
        -IUserService userService
        +GetProfile() Task&lt;IActionResult&gt;
        +UpdateProfile(UpdateProfileRequest) Task&lt;IActionResult&gt;
        +ChangePassword(ChangePasswordRequest) Task&lt;IActionResult&gt;
    }
```

---

## 3. Core Service (Plant Management)

### Domain Layer - Main Entities
```mermaid
classDiagram
    class Plant {
        +Guid Id
        +Guid UserId
        +Guid SpeciesId
        +string Name
        +string Location
        +DateTime PlantedDate
        +int? PlantHeight
        +int? Humidity
        +int? Temperature
        +PlantSpecies Species
        +List&lt;CareLog&gt; CareLogs
        +List&lt;PlantSymptom&gt; Symptoms
    }
    
    class PlantSpecies {
        +Guid Id
        +string Name
        +string ScientificName
        +string Description
        +int WateringFrequencyDays
        +int LightRequirement
        +int OptimalTemperature
        +int OptimalHumidity
        +List&lt;Plant&gt; Plants
    }
    
    class CareLog {
        +Guid Id
        +Guid PlantId
        +DateTime CareDate
        +string CareType
        +string Notes
        +Plant Plant
    }
    
    class PlantSymptom {
        +Guid Id
        +Guid PlantId
        +Guid SymptomId
        +DateTime ObservedDate
        +string Severity
        +Plant Plant
        +Symptom Symptom
    }
    
    class Symptom {
        +Guid Id
        +string Name
        +string Description
        +List&lt;PlantSymptom&gt; PlantSymptoms
    }
    
    Plant "1" --> "1" PlantSpecies
    Plant "1" --> "*" CareLog
    Plant "1" --> "*" PlantSymptom
    PlantSymptom "1" --> "1" Symptom
    PlantSpecies "1" --> "*" Plant
```

### Domain Layer - Consultation & Expert
```mermaid
classDiagram
    class ConsultationRequest {
        +Guid Id
        +Guid UserId
        +Guid? ExpertId
        +Guid PlantId
        +string Title
        +string Description
        +string Status
        +DateTime CreatedAt
        +DateTime? ResolvedAt
        +Plant Plant
        +ExpertProfile Expert
        +List&lt;ChatMessage&gt; Messages
    }
    
    class ExpertProfile {
        +Guid Id
        +Guid UserId
        +string Specialization
        +int YearsOfExperience
        +string Certification
        +double AverageRating
        +User User
        +List&lt;ExpertRating&gt; Ratings
    }
    
    class ExpertRating {
        +Guid Id
        +Guid ExpertId
        +Guid ConsultationId
        +int Rating
        +string Comment
        +ExpertProfile Expert
        +ConsultationRequest Consultation
    }
    
    class ChatMessage {
        +Guid Id
        +Guid ConsultationId
        +Guid SenderId
        +string Message
        +DateTime SentAt
        +ConsultationRequest Consultation
    }
    
    ConsultationRequest "1" --> "*" ChatMessage
    ConsultationRequest "1" --> "0..1" ExpertProfile
    ExpertProfile "1" --> "*" ExpertRating
```

### Domain Layer - Notifications
```mermaid
classDiagram
    class Notification {
        +Guid Id
        +Guid UserId
        +string Title
        +string Message
        +string Type
        +bool IsRead
        +DateTime CreatedAt
        +DateTime? ReadAt
    }
    
    class UserNotificationSetting {
        +Guid Id
        +Guid UserId
        +bool EmailNotifications
        +bool PushNotifications
        +bool InAppNotifications
    }
    
    UserNotificationSetting "1" --> "0..1" Notification
```

### Application Layer - Services
```mermaid
classDiagram
    class PlantService {
        -IPlantRepository plantRepository
        +CreatePlant(CreatePlantRequest) Task&lt;PlantDto&gt;
        +GetPlantById(Guid) Task&lt;PlantDto&gt;
        +GetUserPlants(Guid userId) Task&lt;List&lt;PlantDto&gt;&gt;
        +UpdatePlant(Guid, UpdatePlantRequest) Task&lt;PlantDto&gt;
        +DeletePlant(Guid) Task&lt;bool&gt;
    }
    
    class CareService {
        -ICareLogRepository careLogRepository
        -INotificationService notificationService
        +LogCare(LogCareRequest) Task&lt;CareLogDto&gt;
        +GetCareLogs(Guid plantId) Task&lt;List&lt;CareLogDto&gt;&gt;
        +GetCareSchedule(Guid plantId) Task&lt;CareScheduleDto&gt;
    }
    
    class ConsultationService {
        -IConsultationRepository consultationRepository
        -IChatMessageRepository chatRepository
        +CreateConsultation(CreateConsultationRequest) Task&lt;ConsultationDto&gt;
        +GetConsultation(Guid) Task&lt;ConsultationDto&gt;
        +SendMessage(SendMessageRequest) Task&lt;ChatMessageDto&gt;
        +ResolveConsultation(Guid) Task&lt;bool&gt;
    }
    
    class ExpertService {
        -IExpertProfileRepository expertRepository
        +GetExperts() Task&lt;List&lt;ExpertDto&gt;&gt;
        +GetExpertProfile(Guid) Task&lt;ExpertProfileDto&gt;
        +RateExpert(RateExpertRequest) Task&lt;ExpertRatingDto&gt;
    }
    
    class NotificationService {
        -INotificationRepository notificationRepository
        -IEmailService emailService
        +SendNotification(NotificationDto) Task&lt;void&gt;
        +GetUserNotifications(Guid userId) Task&lt;List&lt;NotificationDto&gt;&gt;
        +MarkAsRead(Guid) Task&lt;bool&gt;
    }
    
    class ChatService {
        -IChatMessageRepository chatRepository
        -IHubContext hubContext
        +SendMessage(SendMessageRequest) Task&lt;ChatMessageDto&gt;
        +GetChatHistory(Guid consultationId) Task&lt;List&lt;ChatMessageDto&gt;&gt;
        +BroadcastNewMessage(ChatMessageDto) Task&lt;void&gt;
    }
    
    class PlantSpeciesService {
        -IPlantSpeciesRepository speciesRepository
        +GetAllSpecies() Task&lt;List&lt;PlantSpeciesDto&gt;&gt;
        +GetSpecies(Guid) Task&lt;PlantSpeciesDto&gt;
        +SearchSpecies(string keyword) Task&lt;List&lt;PlantSpeciesDto&gt;&gt;
    }
```

### API Layer - Controllers
```mermaid
classDiagram
    class PlantsController {
        -IPlantService plantService
        +CreatePlant(CreatePlantRequest) Task&lt;IActionResult&gt;
        +GetPlant(Guid) Task&lt;IActionResult&gt;
        +GetMyPlants() Task&lt;IActionResult&gt;
        +UpdatePlant(Guid, UpdatePlantRequest) Task&lt;IActionResult&gt;
        +DeletePlant(Guid) Task&lt;IActionResult&gt;
    }
    
    class CareController {
        -ICareService careService
        +LogCare(LogCareRequest) Task&lt;IActionResult&gt;
        +GetCareLogs(Guid plantId) Task&lt;IActionResult&gt;
        +GetCareSchedule(Guid plantId) Task&lt;IActionResult&gt;
    }
    
    class ConsultationController {
        -IConsultationService consultationService
        +CreateConsultation(CreateConsultationRequest) Task&lt;IActionResult&gt;
        +GetConsultation(Guid) Task&lt;IActionResult&gt;
        +GetMyConsultations() Task&lt;IActionResult&gt;
    }
    
    class ExpertsController {
        -IExpertService expertService
        +GetExperts() Task&lt;IActionResult&gt;
        +GetExpert(Guid) Task&lt;IActionResult&gt;
        +RateExpert(RateExpertRequest) Task&lt;IActionResult&gt;
    }
    
    class NotificationsController {
        -INotificationService notificationService
        +GetMyNotifications() Task&lt;IActionResult&gt;
        +MarkAsRead(Guid) Task&lt;IActionResult&gt;
    }
    
    class SpeciesController {
        -IPlantSpeciesService speciesService
        +GetSpecies() Task&lt;IActionResult&gt;
        +SearchSpecies(string keyword) Task&lt;IActionResult&gt;
    }
```

### Infrastructure Layer - Repositories
```mermaid
classDiagram
    class IPlantRepository {
        +Create(Plant) Task&lt;Plant&gt;
        +GetById(Guid) Task&lt;Plant?&gt;
        +GetAll() Task&lt;IEnumerable&lt;Plant&gt;&gt;
        +GetByUserId(Guid) Task&lt;IEnumerable&lt;Plant&gt;&gt;
        +Update(Plant) Task&lt;void&gt;
        +Delete(Guid) Task&lt;void&gt;
    }
    
    class ICareLogRepository {
        +Create(CareLog) Task&lt;CareLog&gt;
        +GetByPlantId(Guid) Task&lt;IEnumerable&lt;CareLog&gt;&gt;
        +GetRecent(Guid plantId, int days) Task&lt;IEnumerable&lt;CareLog&gt;&gt;
    }
    
    class IConsultationRepository {
        +Create(ConsultationRequest) Task&lt;ConsultationRequest&gt;
        +GetById(Guid) Task&lt;ConsultationRequest?&gt;
        +GetByUserId(Guid) Task&lt;IEnumerable&lt;ConsultationRequest&gt;&gt;
        +GetByExpertId(Guid) Task&lt;IEnumerable&lt;ConsultationRequest&gt;&gt;
    }
    
    class IExpertProfileRepository {
        +GetAll() Task&lt;IEnumerable&lt;ExpertProfile&gt;&gt;
        +GetById(Guid) Task&lt;ExpertProfile?&gt;
        +GetTopRated(int count) Task&lt;IEnumerable&lt;ExpertProfile&gt;&gt;
    }
    
    class INotificationRepository {
        +Create(Notification) Task&lt;Notification&gt;
        +GetByUserId(Guid) Task&lt;IEnumerable&lt;Notification&gt;&gt;
        +GetUnread(Guid userId) Task&lt;IEnumerable&lt;Notification&gt;&gt;
        +MarkAsRead(Guid) Task&lt;void&gt;
    }
    
    class IChatMessageRepository {
        +Create(ChatMessage) Task&lt;ChatMessage&gt;
        +GetByConsultationId(Guid) Task&lt;IEnumerable&lt;ChatMessage&gt;&gt;
    }
    
    class IPlantSpeciesRepository {
        +GetAll() Task&lt;IEnumerable&lt;PlantSpecies&gt;&gt;
        +GetById(Guid) Task&lt;PlantSpecies?&gt;
        +Search(string keyword) Task&lt;IEnumerable&lt;PlantSpecies&gt;&gt;
    }
```

### SignalR Hubs
```mermaid
classDiagram
    class ChatHub {
        -IHubContext hubContext
        +OnConnectedAsync() Task&lt;void&gt;
        +SendMessage(ChatMessageDto) Task&lt;void&gt;
        +JoinConsultationGroup(Guid consultationId) Task&lt;void&gt;
        +LeaveConsultationGroup(Guid consultationId) Task&lt;void&gt;
    }
    
    class NotificationHub {
        -IHubContext hubContext
        +OnConnectedAsync() Task&lt;void&gt;
        +SendNotification(NotificationDto) Task&lt;void&gt;
        +BroadcastNotification(NotificationDto) Task&lt;void&gt;
    }
```

---

## 4. AI Service (AI Chat Assistant)

### Domain Layer
```mermaid
classDiagram
    class ChatHistory {
        +Guid Id
        +Guid UserId
        +Guid PlantId
        +string Role
        +string Message
        +DateTime Timestamp
        +string? AIContext
    }
```

### Application Layer
```mermaid
classDiagram
    class AIAssistantService {
        -IOllamaService ollamaService
        -IChatHistoryRepository chatRepository
        +ChatWithAI(ChatRequest) Task&lt;AIAssistantResponse&gt;
        +GetCareAdvice(Guid plantId) Task&lt;CareAdviceDto&gt;
        +GetPlantDiagnosis(Guid plantId) Task&lt;DiagnosisDto&gt;
        +GetCareSchedule(Guid plantId) Task&lt;CareScheduleDto&gt;
    }
    
    class OpenAIService {
        -string apiKey
        -IHttpClientFactory httpClientFactory
        +CallOpenAI(string prompt) Task&lt;string&gt;
        +GenerateAIResponse(ChatHistory context) Task&lt;string&gt;
    }
    
    class DTOs {
        ChatRequest
        AIAssistantResponse
        CareAdviceDto
        DiagnosisDto
        CareScheduleDto
        AIStatsResponse
    }
```

### API Layer
```mermaid
classDiagram
    class AIAssistantController {
        -IAIAssistantService aiService
        +Chat(ChatRequest) Task&lt;IActionResult&gt;
        +GetCareAdvice(Guid plantId) Task&lt;IActionResult&gt;
        +GetDiagnosis(Guid plantId) Task&lt;IActionResult&gt;
        +GetStats() Task&lt;IActionResult&gt;
    }
```

### Repository Pattern
```mermaid
classDiagram
    class IChatHistoryRepository {
        +Create(ChatHistory) Task&lt;ChatHistory&gt;
        +GetByUserId(Guid) Task&lt;IEnumerable&lt;ChatHistory&gt;&gt;
        +GetByPlantId(Guid) Task&lt;IEnumerable&lt;ChatHistory&gt;&gt;
    }
```

---

## 5. Gateway Service (API Gateway)

### Architecture
```mermaid
classDiagram
    class OcelotConfiguration {
        +Routes[] routes
        +GlobalConfiguration config
    }
    
    class GatewayController {
        +GetHealth() IActionResult
        +GetRoutes() IActionResult
    }
    
    class AuthenticationMiddleware {
        +InvokeAsync(HttpContext context) Task
    }
    
    class CORSConfiguration {
        +AllowCredentials()
        +AllowAnyOrigin()
        +AllowAnyMethod()
    }
```

### Request Flow
```mermaid
graph LR
    Client["Client Request"]
    
    Gateway["🔀 Ocelot Gateway"]
    
    Auth{Check Auth}
    
    AuthService["IAM Service<br/>5004"]
    CoreService["Core Service<br/>5005"]
    AIService["AI Service<br/>5006"]
    
    Client -->|1. Request| Gateway
    Gateway -->|2. Auth Check| Auth
    Auth -->|3. Validate JWT| AuthService
    Auth -->|✓ Valid| Gateway
    
    Gateway -->|/auth/*| AuthService
    Gateway -->|/api/*| CoreService
    Gateway -->|/ai/*| AIService
    
    style Gateway fill:#FFA500
    style Auth fill:#FF6347
    style AuthService fill:#4169E1
    style CoreService fill:#228B22
    style AIService fill:#8B008B
```

---

## 6. Cross-Service Communication

### gRPC Services
```mermaid
graph TB
    Core["Core Service<br/>5005"]
    IAM["IAM Service<br/>5004"]
    AI["AI Service<br/>5006"]
    
    Core -->|gRPC Port 50011<br/>Fetch User Info| IAM
    Core -->|gRPC Port 50012<br/>Get AI Response| AI
    
    style Core fill:#228B22
    style IAM fill:#4169E1
    style AI fill:#8B008B
```

### Data Flow Diagram
```mermaid
sequenceDiagram
    participant Client
    participant Gateway
    participant IAM
    participant Core
    participant AI
    participant DB
    
    Client->>Gateway: POST /auth/login
    Gateway->>IAM: Forward to IAM Service
    IAM->>DB: Verify credentials
    IAM-->>Gateway: JWT Token
    Gateway-->>Client: Auth Token
    
    Client->>Gateway: POST /api/plants (with JWT)
    Gateway->>Core: Forward with JWT
    Core->>Core: Validate JWT
    Core->>DB: Create plant
    Core-->>Gateway: Plant Created
    Gateway-->>Client: Success
    
    Client->>Gateway: POST /api/consultation
    Gateway->>Core: Create consultation
    Core->>Core: Get plant info
    Core->>DB: Save consultation
    Core-->>Gateway: Consultation ID
    Gateway-->>Client: Consultation created
    
    Client->>Gateway: POST /ai/chat
    Gateway->>AI: Chat request
    AI->>AI: Generate response
    AI->>DB: Save chat history
    AI-->>Gateway: AI Response
    Gateway-->>Client: Response
```

---

## 7. DTO Classes Overview

### IAM Service DTOs
```
- RegisterRequest: email, password, fullName
- LoginRequest: email, password
- AuthResponse: accessToken, refreshToken, expiresIn, user
- UserDto: id, email, fullName, phoneNumber, isEmailVerified
- VerifyEmailRequest: code
- ChangePasswordRequest: oldPassword, newPassword
```

### Core Service DTOs
```
- PlantDto: id, name, species, location, plantedDate, currentHealth
- CreatePlantRequest: name, speciesId, location
- CareLogDto: id, careDate, careType, notes
- LogCareRequest: plantId, careType, notes
- ConsultationDto: id, title, description, status, expert
- ChatMessageDto: id, senderId, message, sentAt
- NotificationDto: id, title, message, type, isRead
- ExpertProfileDto: id, specialization, yearsOfExperience, averageRating
```

### AI Service DTOs
```
- ChatRequest: plantId, message, conversationContext
- AIAssistantResponse: response, confidence, timestamp
- CareAdviceDto: advice, frequency, nextCareDate
- DiagnosisDto: possibleIssues, recommendations, severity
- CareScheduleDto: wateringDates, fertilizingDates, pruningDates
- AIStatsResponse: totalChats, averageResponseTime, accuracy
```

---

## 8. Technology Stack

| Layer | Technology |
|-------|-----------|
| **API Gateway** | Ocelot, ASP.NET Core |
| **Services Framework** | ASP.NET Core 8.0 |
| **Authentication** | JWT, OAuth2 |
| **Real-time Communication** | SignalR (WebSockets) |
| **Inter-service Communication** | gRPC |
| **Database** | PostgreSQL |
| **Cache** | Redis (optional) |
| **Email** | SMTP, SendGrid |
| **AI** | Ollama, OpenAI API |
| **ORM** | Entity Framework Core |
| **Testing** | xUnit, Moq |
| **Containerization** | Docker, Docker Compose |

---

## 9. API Endpoints Summary

### IAM Service (Port 5004)
```
POST   /api/auth/register              - Register new user
POST   /api/auth/login                 - Login user
POST   /api/auth/refresh-token         - Refresh JWT
POST   /api/auth/verify-email          - Verify email
GET    /api/users/profile              - Get user profile
PUT    /api/users/profile              - Update profile
POST   /api/users/change-password      - Change password
```

### Core Service (Port 5005)
```
GET    /api/plants                     - Get all user plants
POST   /api/plants                     - Create plant
GET    /api/plants/{id}                - Get plant details
PUT    /api/plants/{id}                - Update plant
DELETE /api/plants/{id}                - Delete plant

POST   /api/care/log                   - Log care activity
GET    /api/care/{plantId}/logs        - Get care history
GET    /api/care/{plantId}/schedule    - Get care schedule

GET    /api/species                    - Get plant species
GET    /api/species/{id}               - Get species details
GET    /api/species/search?q=keyword   - Search species

POST   /api/consultations              - Create consultation
GET    /api/consultations/{id}         - Get consultation
GET    /api/consultations              - Get user consultations
POST   /api/consultations/{id}/resolve - Resolve consultation

GET    /api/experts                    - Get all experts
GET    /api/experts/{id}               - Get expert profile
POST   /api/experts/{id}/rate          - Rate expert

GET    /api/notifications              - Get notifications
POST   /api/notifications/{id}/read    - Mark as read
```

### AI Service (Port 5006)
```
POST   /api/ai-assistant/chat          - Chat with AI
GET    /api/ai-assistant/advice/{plantId} - Get care advice
GET    /api/ai-assistant/diagnosis/{plantId} - Get diagnosis
GET    /api/ai-assistant/schedule/{plantId} - Get care schedule
GET    /api/ai-assistant/stats         - Get AI statistics
```

---

## 10. Database Schema Overview

### IAM Schema
```sql
CREATE SCHEMA iam;

CREATE TABLE iam.users (
    id UUID PRIMARY KEY,
    email VARCHAR(255) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    full_name VARCHAR(255),
    phone_number VARCHAR(20),
    is_email_verified BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP,
    updated_at TIMESTAMP
);

CREATE TABLE iam.refresh_tokens (
    id UUID PRIMARY KEY,
    user_id UUID REFERENCES iam.users(id),
    token TEXT NOT NULL,
    expiry_date TIMESTAMP,
    is_revoked BOOLEAN DEFAULT FALSE
);

CREATE TABLE iam.verification_codes (
    id UUID PRIMARY KEY,
    user_id UUID REFERENCES iam.users(id),
    code VARCHAR(10) NOT NULL,
    purpose VARCHAR(50),
    expiry_date TIMESTAMP,
    is_used BOOLEAN DEFAULT FALSE
);
```

### Core Schema
```sql
CREATE SCHEMA core;

CREATE TABLE core.plant_species (
    id UUID PRIMARY KEY,
    name VARCHAR(255) NOT NULL,
    scientific_name VARCHAR(255),
    description TEXT,
    watering_frequency_days INT,
    light_requirement INT,
    optimal_temperature INT,
    optimal_humidity INT
);

CREATE TABLE core.plants (
    id UUID PRIMARY KEY,
    user_id UUID REFERENCES iam.users(id),
    species_id UUID REFERENCES core.plant_species(id),
    name VARCHAR(255) NOT NULL,
    location VARCHAR(255),
    planted_date DATE,
    plant_height INT,
    humidity INT,
    temperature INT,
    created_at TIMESTAMP,
    updated_at TIMESTAMP
);

CREATE TABLE core.care_logs (
    id UUID PRIMARY KEY,
    plant_id UUID REFERENCES core.plants(id),
    care_date TIMESTAMP,
    care_type VARCHAR(50),
    notes TEXT
);

CREATE TABLE core.consultations (
    id UUID PRIMARY KEY,
    user_id UUID REFERENCES iam.users(id),
    expert_id UUID REFERENCES iam.users(id),
    plant_id UUID REFERENCES core.plants(id),
    title VARCHAR(255),
    description TEXT,
    status VARCHAR(50),
    created_at TIMESTAMP,
    resolved_at TIMESTAMP
);

CREATE TABLE core.notifications (
    id UUID PRIMARY KEY,
    user_id UUID REFERENCES iam.users(id),
    title VARCHAR(255),
    message TEXT,
    type VARCHAR(50),
    is_read BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP,
    read_at TIMESTAMP
);
```

### AI Schema
```sql
CREATE SCHEMA ai;

CREATE TABLE ai.chat_histories (
    id UUID PRIMARY KEY,
    user_id UUID REFERENCES iam.users(id),
    plant_id UUID REFERENCES core.plants(id),
    role VARCHAR(50),
    message TEXT,
    timestamp TIMESTAMP,
    ai_context TEXT
);
```

---

## 11. Security Architecture

```mermaid
graph TB
    Client["🔐 Client"]
    
    Gateway["API Gateway<br/>CORS + Rate Limiting"]
    
    Auth["JWT Authentication<br/>Bearer Token"]
    
    AuthService["IAM Service<br/>Password Hashing<br/>Email Verification"]
    
    Services["Microservices<br/>Require Valid JWT<br/>Scope-based Auth"]
    
    DB["Database<br/>Encrypted Passwords<br/>SSL Connection"]
    
    Client -->|HTTPS| Gateway
    Gateway -->|CORS Check| Client
    Gateway -->|JWT| Auth
    Auth -->|Validate| AuthService
    AuthService -->|Hash + Salt| DB
    Gateway -->|Authorized| Services
    Services -->|Secure Query| DB
    
    style Client fill:#90EE90
    style Gateway fill:#FFA500
    style Auth fill:#FF6347
    style AuthService fill:#4169E1
    style Services fill:#228B22
    style DB fill:#696969
```

---

**Generated**: 2026-07-01  
**Version**: 1.0  
**Status**: Complete Architecture
