# PlantCare Microservices - Chi tiết Sequence Diagrams

---

## 📚 Mục lục

1. [User Registration Flow](#1-user-registration-flow)
2. [User Login Flow](#2-user-login-flow)
3. [Create Plant Flow](#3-create-plant-flow)
4. [Log Care Activity Flow](#4-log-care-activity-flow)
5. [Consultation Request Flow](#5-consultation-request-flow)
6. [Consultation Chat Flow](#6-consultation-chat-flow)
7. [AI Chat Flow](#7-ai-chat-flow)
8. [Real-time Notification Flow](#8-real-time-notification-flow)
9. [Get Care Schedule Flow](#9-get-care-schedule-flow)
10. [Expert Rating Flow](#10-expert-rating-flow)
11. [Refresh Token Flow](#11-refresh-token-flow)
12. [Error Handling Flows](#12-error-handling-flows)

---

## 1. User Registration Flow

### Diagram
```mermaid
sequenceDiagram
    participant User
    participant Gateway as API Gateway
    participant IAM as IAM Service
    participant DB as PostgreSQL
    participant Email as Email Service
    
    User->>Gateway: POST /api/auth/register<br/>{email, password, fullName}
    
    activate Gateway
    Gateway->>IAM: Forward registration request
    deactivate Gateway
    
    activate IAM
    IAM->>IAM: Validate input<br/>(email format, password strength)
    
    alt Input validation fails
        IAM-->>Gateway: 400 Bad Request
        Gateway-->>User: Validation error
    else Input valid
        IAM->>IAM: Hash password<br/>(bcrypt + salt)
        
        IAM->>DB: INSERT INTO iam.users
        activate DB
        DB->>DB: Create user record<br/>with email, passwordHash
        DB-->>IAM: User created<br/>userId, timestamp
        deactivate DB
        
        IAM->>IAM: Generate verification code<br/>(6 digit code)
        
        IAM->>DB: INSERT INTO iam.verification_codes
        activate DB
        DB->>DB: Store code with<br/>expiry (10 minutes)
        DB-->>IAM: Code stored
        deactivate DB
        
        IAM->>Email: SendVerificationEmail()<br/>(email, code)
        activate Email
        Email->>Email: Format email template
        Email-->>User: Send email with code
        deactivate Email
        
        IAM-->>Gateway: 201 Created<br/>{userId, message}
        Gateway-->>User: Registration successful<br/>Check email for verification
    end
```

### Giải thích chi tiết

**Bước 1: Client gửi đăng ký**
- User điền form: email, password, fullName
- Gateway nhận request POST `/api/auth/register`

**Bước 2: Gateway chuyển tiếp**
- API Gateway (Ocelot) định tuyến request tới IAM Service
- Giữ nguyên request headers và body

**Bước 3: IAM Service xác thực input**
- Kiểm tra format email (valid email format)
- Kiểm tra độ mạnh password (minimum 8 chars, numbers, symbols)
- Kiểm tra email không trùng trong database

**Bước 4: Hash password**
- Dùng bcrypt library để hash password
- Tạo salt ngẫu nhiên để tăng bảo mật
- Lưu trữ hash, không lưu password nguyên bản

**Bước 5: Lưu user vào database**
- Tạo record trong table `iam.users`
- Lưu: email, passwordHash, fullName, isEmailVerified=false
- Database trả lại userId tự động sinh bằng GUID

**Bước 6: Tạo verification code**
- Sinh code 6 chữ số ngẫu nhiên
- Lưu vào table `iam.verification_codes` với expiry time 10 phút

**Bước 7: Gửi email xác nhận**
- Email Service nhận email, code
- Format và gửi email qua SMTP
- User nhận email với link xác nhận

**Bước 8: Phản hồi thành công**
- IAM trả về 201 Created
- Gửi userId và message "Check email for verification"

---

## 2. User Login Flow

### Diagram
```mermaid
sequenceDiagram
    participant User
    participant Gateway as API Gateway
    participant IAM as IAM Service
    participant DB as PostgreSQL
    participant JWT as JWT Generator
    
    User->>Gateway: POST /api/auth/login<br/>{email, password}
    
    activate Gateway
    Gateway->>IAM: Forward login request
    deactivate Gateway
    
    activate IAM
    IAM->>DB: SELECT * FROM iam.users<br/>WHERE email = ?
    activate DB
    DB-->>IAM: User record or null
    deactivate DB
    
    alt User not found
        IAM-->>Gateway: 401 Unauthorized
        Gateway-->>User: Invalid email or password
    else User found
        IAM->>IAM: Compare password<br/>bcrypt.verify(inputPassword, hash)
        
        alt Password incorrect
            IAM-->>Gateway: 401 Unauthorized
            Gateway-->>User: Invalid email or password
        else Password correct
            alt User email not verified
                IAM-->>Gateway: 403 Forbidden
                Gateway-->>User: Please verify email first
            else Email verified
                IAM->>JWT: GenerateToken()<br/>(userId, email, roles)
                activate JWT
                JWT->>JWT: Create JWT payload<br/>with claims
                JWT->>JWT: Sign with secret key
                JWT->>JWT: Create refresh token
                JWT-->>IAM: accessToken, refreshToken
                deactivate JWT
                
                IAM->>DB: INSERT INTO iam.refresh_tokens
                activate DB
                DB->>DB: Store refreshToken<br/>with expiry (7 days)
                DB-->>IAM: Token stored
                deactivate DB
                
                IAM-->>Gateway: 200 OK<br/>{accessToken, refreshToken, expiresIn, user}
                Gateway-->>User: Login successful<br/>Store JWT in localStorage
            end
        end
    end
```

### Giải thích chi tiết

**Bước 1: User gửi credentials**
- User nhập email và password vào form login
- Frontend gửi POST request tới Gateway

**Bước 2: Gateway định tuyến**
- Ocelot gateway kiểm tra endpoint `/api/auth/login`
- Chuyển tiếp tới IAM Service port 5004

**Bước 3: Tìm user trong database**
- IAM query database: SELECT user WHERE email = input_email
- Database trả về user record hoặc null

**Bước 4a: Nếu user không tồn tại**
- Trả về 401 Unauthorized
- Message: "Invalid email or password" (không nói user không tồn tại vì bảo mật)

**Bước 4b: User tồn tại - xác minh password**
- Dùng bcrypt.verify(inputPassword, storedHash)
- So sánh password input với hash đã lưu
- Không bao giờ so sánh plaintext passwords

**Bước 5a: Password sai**
- Trả về 401 Unauthorized

**Bước 5b: Password đúng - kiểm tra email verified**
- Kiểm tra flag `isEmailVerified` trong user record
- Nếu chưa verify: trả 403 Forbidden

**Bước 6: Tạo JWT Token**
- JWT Generator tạo access token:
  - Header: {alg: "HS256", typ: "JWT"}
  - Payload: {userId, email, roles, iat, exp}
  - Signature: HMAC-SHA256(header.payload, secret)
- Thời hạn: 15-30 phút
- Cũng tạo refresh token (7 ngày)

**Bước 7: Lưu refresh token**
- Lưu refresh token vào database
- Để sau này có thể refresh access token
- Lưu expiry date = now + 7 days

**Bước 8: Phản hồi login thành công**
- Trả 200 OK
- Gửi: accessToken, refreshToken, expiresIn, user info
- Frontend lưu tokens vào localStorage

---

## 3. Create Plant Flow

### Diagram
```mermaid
sequenceDiagram
    participant User
    participant Gateway as API Gateway
    participant Core as Core Service
    participant IAM as IAM Service
    participant DB as PostgreSQL
    participant gRPC as gRPC
    
    User->>Gateway: POST /api/plants<br/>{name, speciesId, location}<br/>Header: Authorization: Bearer JWT
    
    activate Gateway
    Gateway->>Gateway: Extract JWT token
    Gateway->>IAM: Verify JWT (gRPC)
    activate gRPC
    IAM->>IAM: Validate JWT signature<br/>Check expiry time
    alt JWT invalid or expired
        IAM-->>IAM: Return 401
        IAM-->>Gateway: Unauthorized
        Gateway-->>User: 401 Unauthorized
    else JWT valid
        IAM-->>IAM: Extract userId from JWT
        IAM-->>Gateway: Return userId + roles
        deactivate gRPC
        Gateway->>Core: Forward request + userId
        deactivate Gateway
        
        activate Core
        Core->>Core: Extract userId from JWT
        Core->>Core: Validate input<br/>(name not empty, speciesId valid)
        
        alt Input invalid
            Core-->>Gateway: 400 Bad Request
            Gateway-->>User: Validation error
        else Input valid
            Core->>DB: SELECT * FROM core.plant_species<br/>WHERE id = speciesId
            activate DB
            DB-->>Core: PlantSpecies record or null
            deactivate DB
            
            alt Species not found
                Core-->>Gateway: 404 Not Found
                Gateway-->>User: Plant species not found
            else Species found
                Core->>DB: INSERT INTO core.plants
                activate DB
                DB->>DB: Create plant record<br/>userId, speciesId, name, location<br/>Create timestamps
                DB-->>Core: Plant created with id
                deactivate DB
                
                Core->>Core: Build PlantDto response<br/>Map entity to DTO
                Core-->>Gateway: 201 Created<br/>{plantId, name, species, location...}
                Gateway-->>User: Plant created successfully
            end
        end
    end
```

### Giải thích chi tiết

**Bước 1: User gửi request tạo plant**
- User gửi POST `/api/plants`
- Body: {name, speciesId, location}
- Header: Authorization: Bearer JWT_TOKEN

**Bước 2: Gateway xác thực**
- Extract JWT token từ Authorization header
- Gọi IAM Service qua gRPC để verify JWT

**Bước 3: IAM xác minh JWT**
- Check chữ ký JWT bằng secret key
- Kiểm tra expiry time (hết hạn chưa)
- Nếu invalid: trả 401

**Bước 4: JWT hợp lệ**
- IAM extract userId từ JWT payload
- Trả userId lại cho Gateway

**Bước 5: Gateway chuyển tiếp tới Core**
- Gửi request tới Core Service
- Kèm userId đã xác thực

**Bước 6: Core xác thực input**
- Kiểm tra name không rỗng
- Kiểm tra speciesId format là GUID hợp lệ
- Nếu không hợp lệ: 400 Bad Request

**Bước 7: Tìm plant species**
- Query database SELECT PlantSpecies WHERE id = speciesId
- Kiểm tra xem loài cây đó có tồn tại không

**Bước 8a: Species không tìm thấy**
- Trả 404 Not Found
- Message: "Plant species not found"

**Bước 8b: Species tìm thấy**
- Tạo plant record mới
- INSERT INTO plants: userId, speciesId, name, location
- Database tự động sinh plantId (GUID) và timestamps

**Bước 9: Tạo response**
- Core Service map Plant entity thành PlantDto
- PlantDto chứa: plantId, name, species info, location, plantedDate, etc.

**Bước 10: Phản hồi thành công**
- Trả 201 Created
- Gửi PlantDto về cho user

---

## 4. Log Care Activity Flow

### Diagram
```mermaid
sequenceDiagram
    participant User
    participant Gateway as API Gateway
    participant Core as Core Service
    participant DB as PostgreSQL
    participant Notification as Notification Service
    participant Hub as SignalR Hub
    
    User->>Gateway: POST /api/care/log<br/>{plantId, careType, notes}<br/>+ JWT
    
    activate Gateway
    Gateway->>Core: Verify JWT & forward
    deactivate Gateway
    
    activate Core
    Core->>Core: Extract userId from JWT
    Core->>DB: SELECT * FROM core.plants<br/>WHERE id = plantId AND userId = userId
    activate DB
    DB-->>Core: Plant record or null
    deactivate DB
    
    alt Plant not found or unauthorized
        Core-->>Gateway: 403 Forbidden or 404
        Gateway-->>User: Not found or unauthorized
    else Plant found
        Core->>Core: Validate careType<br/>(watering, fertilizing, pruning)
        
        alt Invalid careType
            Core-->>Gateway: 400 Bad Request
            Gateway-->>User: Invalid care type
        else Valid careType
            Core->>DB: INSERT INTO core.care_logs
            activate DB
            DB->>DB: Create care log record<br/>plantId, careType, notes, timestamp
            DB-->>Core: CareLog created
            deactivate DB
            
            Core->>Core: Calculate next care date<br/>based on careType + plantSpecies
            
            Core->>Notification: SendNotification()
            activate Notification
            Notification->>DB: INSERT INTO core.notifications
            activate DB
            DB->>DB: Store notification<br/>userId, title, message
            DB-->>Notification: Notification saved
            deactivate DB
            
            Notification->>Hub: BroadcastNotification()
            activate Hub
            Hub-->>User: WebSocket push notification<br/>Real-time alert
            deactivate Hub
            deactivate Notification
            
            Core-->>Gateway: 201 Created<br/>{careLogId, careDate, careType, nextCareDate}
            Gateway-->>User: Care logged successfully
        end
    end
```

### Giải thích chi tiết

**Bước 1: User log care activity**
- User thực hiện việc chăm sóc (tưới nước, bón phân, cắt tỉa)
- Gửi POST `/api/care/log`
- Body: {plantId, careType, notes}

**Bước 2: Xác thực JWT**
- Gateway verify JWT token
- Chuyển tiếp request tới Core Service

**Bước 3: Core lấy userId từ JWT**
- Extract userId từ JWT payload
- Query tìm plant record của user

**Bước 4a: Plant không tồn tại hoặc không phải của user**
- Trả 403 Forbidden (unauthorized)
- Hoặc 404 Not Found

**Bước 4b: Plant tồn tại**
- Validate careType: phải là một trong {watering, fertilizing, pruning, repotting, etc.}
- Nếu invalid: 400 Bad Request

**Bước 5: Tạo care log**
- INSERT INTO care_logs: plantId, careType, notes, timestamp
- Database lưu record

**Bước 6: Tính toán ngày chăm sóc tiếp theo**
- Dựa vào loại chăm sóc (careType)
- Dựa vào đặc tính của loài cây (PlantSpecies)
- Ví dụ: nếu tưới nước, next care date = today + watering_frequency_days

**Bước 7: Tạo notification**
- Notification Service tạo thông báo
- Title: "Care logged successfully"
- Message: "You logged [careType] for [plantName]"
- Lưu vào database

**Bước 8: Real-time push notification**
- SignalR Hub broadcast notification
- Nếu user đang connect: push real-time via WebSocket
- User nhận thông báo ngay lập tức trên app

**Bước 9: Phản hồi**
- Core trả 201 Created
- Gửi: careLogId, careDate, careType, nextCareDate

---

## 5. Consultation Request Flow

### Diagram
```mermaid
sequenceDiagram
    participant User
    participant Gateway as API Gateway
    participant Core as Core Service
    participant DB as PostgreSQL
    participant Expert as Expert matching
    participant Hub as SignalR Hub
    
    User->>Gateway: POST /api/consultations<br/>{plantId, title, description}<br/>+ JWT
    
    activate Gateway
    Gateway->>Core: Verify JWT & forward
    deactivate Gateway
    
    activate Core
    Core->>Core: Extract userId from JWT
    Core->>DB: SELECT * FROM core.plants<br/>WHERE id = plantId AND userId = userId
    activate DB
    DB-->>Core: Plant record
    deactivate DB
    
    alt Plant not found
        Core-->>Gateway: 404 Not Found
        Gateway-->>User: Plant not found
    else Plant found
        Core->>Core: Validate input<br/>(title, description length)
        
        alt Input invalid
            Core-->>Gateway: 400 Bad Request
            Gateway-->>User: Validation error
        else Input valid
            Core->>DB: INSERT INTO core.consultations
            activate DB
            DB->>DB: Create consultation record<br/>userId, plantId, title, description<br/>status = 'pending', expertId = null
            DB-->>Core: Consultation created with id
            deactivate DB
            
            Core->>Expert: FindAvailableExperts()
            activate Expert
            Expert->>DB: SELECT * FROM core.expert_profiles<br/>ORDER BY averageRating DESC<br/>LIMIT top 5 available
            activate DB
            DB-->>Expert: List of top experts
            deactivate DB
            deactivate Expert
            
            Core->>Core: Select expert<br/>(highest rating + availability)
            
            Core->>DB: UPDATE consultations<br/>SET expertId = selected_expert_id<br/>status = 'assigned'
            activate DB
            DB-->>Core: Updated
            deactivate DB
            
            Core->>Hub: BroadcastToExpert()
            activate Hub
            Hub-->>Expert: WebSocket notification<br/>New consultation assigned
            deactivate Hub
            
            Core-->>Gateway: 201 Created<br/>{consultationId, status, assignedExpert}
            Gateway-->>User: Consultation created<br/>Expert assigned
        end
    end
```

### Giải thích chi tiết

**Bước 1: User tạo request tư vấn**
- User chọn plant và mô tả vấn đề
- Gửi POST `/api/consultations`
- Body: {plantId, title, description}

**Bước 2: Xác thực và lấy plant**
- Gateway verify JWT
- Core extract userId từ JWT
- Tìm plant record của user

**Bước 3a: Plant không tìm thấy**
- Trả 404 Not Found

**Bước 3b: Plant tồn tại**
- Validate input: title, description không rỗng
- Kiểm tra độ dài strings

**Bước 4: Tạo consultation record**
- INSERT INTO consultations
- userId (người tạo request)
- plantId (cây cần tư vấn)
- title, description
- status = 'pending'
- expertId = null (chưa assign expert)
- createdAt = timestamp hiện tại

**Bước 5: Tìm expert phù hợp**
- Expert matching service
- Query database lấy danh sách experts
- Sắp xếp theo averageRating (cao nhất trước)
- Lấy top 5 experts có sẵn

**Bước 6: Chọn expert**
- Dựa vào rating cao nhất
- Dựa vào có free time không
- Dựa vào specialization phù hợp không

**Bước 7: Update consultation record**
- UPDATE consultations SET expertId, status = 'assigned'
- Database lưu expert được assign

**Bước 8: Thông báo expert qua WebSocket**
- SignalR Hub gửi thông báo tới expert
- Nếu expert đang online: nhận ngay lập tức
- Notification: "New consultation assigned: [title]"

**Bước 9: Phản hồi user**
- Trả 201 Created
- Gửi consultationId, status, assignedExpert info
- User thấy expert đã được assign

---

## 6. Consultation Chat Flow

### Diagram
```mermaid
sequenceDiagram
    participant User
    participant Gateway as API Gateway
    participant Core as Core Service
    participant ChatHub as SignalR ChatHub
    participant DB as PostgreSQL
    participant Expert
    
    User->>Gateway: WebSocket /consultations<br/>Connect + JWT
    activate Gateway
    Gateway->>ChatHub: Establish WebSocket
    deactivate Gateway
    
    activate ChatHub
    ChatHub->>ChatHub: Verify JWT
    ChatHub->>ChatHub: Get userId from JWT
    alt JWT invalid
        ChatHub-->>User: 401 Unauthorized disconnect
    else JWT valid
        ChatHub->>ChatHub: Add user to SignalR group<br/>group = consultationId
        
        Note over User,Expert: Chat Session Active
        
        User->>ChatHub: Send message<br/>{consultationId, message}
        activate ChatHub
        
        ChatHub->>Core: SaveMessage()
        activate Core
        Core->>DB: INSERT INTO core.chat_messages
        activate DB
        DB->>DB: Store message<br/>consultationId, senderId, message, timestamp
        DB-->>Core: Message saved with id
        deactivate DB
        deactivate Core
        
        ChatHub->>ChatHub: Broadcast to group<br/>(user + expert)
        ChatHub-->>User: Echo - your message sent
        ChatHub-->>Expert: New message from user
        
        Expert->>ChatHub: Send reply<br/>{consultationId, message}
        
        ChatHub->>Core: SaveMessage()
        activate Core
        Core->>DB: INSERT INTO core.chat_messages
        activate DB
        DB->>DB: Store expert reply
        DB-->>Core: Saved
        deactivate DB
        deactivate Core
        
        ChatHub-->>Expert: Echo - your message sent
        ChatHub-->>User: New message from expert
        
        Note over User,Expert: After consultation resolved
        
        Expert->>ChatHub: ResolveCons({consultationId})
        
        ChatHub->>Core: UpdateConsultation()
        activate Core
        Core->>DB: UPDATE consultations<br/>status = 'resolved'<br/>resolvedAt = timestamp
        activate DB
        DB-->>Core: Updated
        deactivate DB
        deactivate Core
        
        ChatHub->>ChatHub: Broadcast to group
        ChatHub-->>User: Consultation resolved
        ChatHub-->>Expert: Consultation resolved
        
        ChatHub->>ChatHub: Close chat group<br/>Both users disconnected
        
    end
    deactivate ChatHub
```

### Giải thích chi tiết

**Bước 1: User kết nối WebSocket**
- User mở consultation detail page
- Client kết nối tới SignalR ChatHub
- Gửi JWT token trong connection string

**Bước 2: ChatHub xác thực JWT**
- Verify JWT signature
- Extract userId
- Nếu invalid: 401 Unauthorized, disconnect

**Bước 3: Thêm user vào SignalR group**
- ChatHub thêm user connection vào group
- Group name = consultationId
- Cách này: chỉ user + expert trong group này nhận messages

**Bước 4: User gửi message**
- User nhập message trong chat box
- Click send → gửi message tới ChatHub
- Payload: {consultationId, message}

**Bước 5: Lưu message vào database**
- Core Service nhận message từ ChatHub
- INSERT INTO chat_messages
- Lưu: consultationId, senderId (userId), message, timestamp

**Bước 6: Broadcast message tới group**
- ChatHub gửi message tới tất cả users trong group
- User thấy echo của message họ gửi
- Expert nhận message mới từ user

**Bước 7: Expert reply**
- Expert đọc message
- Nhập reply
- Gửi lại qua WebSocket

**Bước 8: Lưu expert reply**
- Tương tự bước 5, nhưng senderId = expertId

**Bước 9: Broadcast expert reply**
- User nhận message mới từ expert
- Real-time chat experience

**Bước 10: Expert resolve consultation**
- Sau khi xong tư vấn
- Expert gửi ResolveCons command

**Bước 11: Update consultation status**
- Core update status = 'resolved'
- Set resolvedAt = timestamp

**Bước 12: Notify both users**
- ChatHub broadcast "Consultation resolved"
- User và expert nhận notification

**Bước 13: Close chat group**
- ChatHub close connection
- Cả hai bên disconnect

---

## 7. AI Chat Flow

### Diagram
```mermaid
sequenceDiagram
    participant User
    participant Gateway as API Gateway
    participant Core as Core Service
    participant AI as AI Service
    participant Ollama as Ollama LLM
    participant OpenAI as OpenAI API
    participant DB as PostgreSQL
    
    User->>Gateway: POST /api/ai-assistant/chat<br/>{plantId, message}<br/>+ JWT
    
    activate Gateway
    Gateway->>AI: Verify JWT & forward
    deactivate Gateway
    
    activate AI
    AI->>AI: Extract userId from JWT
    AI->>Core: GetPlantInfo(plantId, userId)<br/>gRPC call
    activate Core
    Core->>DB: SELECT plant<br/>with species info
    activate DB
    DB-->>Core: Plant + PlantSpecies
    deactivate DB
    Core-->>AI: Plant details (name, species, history)
    deactivate Core
    
    AI->>DB: SELECT * FROM ai.chat_histories<br/>WHERE plantId ORDER BY timestamp DESC<br/>LIMIT 10
    activate DB
    DB-->>AI: Recent chat history
    deactivate DB
    
    AI->>AI: Build context from history<br/>Prepare system prompt with plant info
    
    AI->>Ollama: CallOllama()<br/>(system_prompt + message + context)
    activate Ollama
    Ollama->>Ollama: Run local LLM model<br/>(e.g., llama2, mistral)
    Ollama-->>AI: AI response
    deactivate Ollama
    
    alt Ollama timeout or error
        AI->>OpenAI: Fallback to OpenAI
        activate OpenAI
        OpenAI->>OpenAI: Call GPT API
        OpenAI-->>AI: Response from GPT
        deactivate OpenAI
    else Ollama success
        Note over AI: Use Ollama response
    end
    
    AI->>DB: INSERT INTO ai.chat_histories
    activate DB
    DB->>DB: Save user message + AI response<br/>timestamp, context
    DB-->>AI: Saved
    deactivate DB
    
    AI->>AI: Parse response<br/>Extract care advice, schedule
    
    AI-->>Gateway: 200 OK<br/>{response, confidence, nextActions}
    Gateway-->>User: AI response displayed
```

### Giải thích chi tiết

**Bước 1: User chat với AI**
- User nhập câu hỏi về cây
- Gửi POST `/api/ai-assistant/chat`
- Ví dụ: "Why are the leaves yellow?"

**Bước 2: Gateway xác thực**
- Verify JWT
- Chuyển tiếp tới AI Service

**Bước 3: AI Service lấy thông tin cây**
- Call Core Service qua gRPC
- GetPlantInfo(plantId, userId)
- Lấy: plant name, species, age, previous care logs

**Bước 4: Lấy lịch sử chat**
- Query AI.chat_histories
- Lấy 10 messages gần nhất
- Để tạo context cho AI

**Bước 5: Xây dựng system prompt**
- AI Service chuẩn bị prompt cho LLM
- System prompt: "You are a plant care assistant. The user has a [plant_species] plant named [name], age [months] months..."
- Thêm context từ chat history
- Thêm user message hiện tại

**Bước 6: Gọi Ollama LLM**
- Ollama là LLM chạy local
- Gọi Ollama với prompt đã chuẩn bị
- Ollama chạy model (llama2, mistral, etc.)
- Trả về AI response

**Bước 7a: Nếu Ollama timeout/error**
- Fallback tới OpenAI API
- Call GPT-3.5 hoặc GPT-4
- Trả về response từ OpenAI

**Bước 7b: Nếu Ollama thành công**
- Dùng response từ Ollama

**Bước 8: Lưu chat history**
- INSERT INTO ai.chat_histories
- Lưu: userId, plantId, role='user', message, timestamp
- Lưu: userId, plantId, role='assistant', response, timestamp

**Bước 9: Parse response**
- AI Service parse response
- Extract: care advice, suggested actions, schedule

**Bước 10: Phản hồi user**
- Trả 200 OK
- Gửi: response, confidence score, next actions

---

## 8. Real-time Notification Flow

### Diagram
```mermaid
sequenceDiagram
    participant User
    participant Frontend as Frontend
    participant Gateway as API Gateway
    participant Core as Core Service
    participant NotifHub as SignalR NotificationHub
    participant DB as PostgreSQL
    
    Note over User: Background Task/Scheduler
    
    loop Every 1 hour
        Core->>Core: CheckCareSchedules()
        
        Core->>DB: SELECT plants WHERE<br/>nextCareDate <= TODAY
        activate DB
        DB-->>Core: List of plants needing care
        deactivate DB
        
        loop For each plant
            Core->>Core: Get plant info<br/>owner userId
            
            alt User has notification enabled
                Core->>DB: INSERT INTO notifications
                activate DB
                DB->>DB: Create notification record<br/>userId, title, message, type='care_reminder'
                DB-->>Core: Notification saved
                deactivate DB
                
                alt User is online
                    Core->>NotifHub: SendNotification()
                    activate NotifHub
                    NotifHub-->>Frontend: WebSocket push<br/>"Time to water [plant_name]"
                    deactivate NotifHub
                    
                    Frontend-->>User: Toast notification<br/>Real-time alert
                else User is offline
                    Note over Core: Store in DB, deliver on next login
                end
            else User disabled notifications
                Note over Core: Skip sending
            end
        end
    end
    
    User->>Frontend: Open App
    activate Frontend
    Frontend->>Gateway: GET /api/notifications
    activate Gateway
    Gateway->>Core: Forward
    deactivate Gateway
    
    activate Core
    Core->>DB: SELECT notifications<br/>WHERE userId = ? AND isRead = false<br/>ORDER BY createdAt DESC
    activate DB
    DB-->>Core: Unread notifications
    deactivate DB
    
    Core-->>Gateway: List of notifications
    Gateway-->>Frontend: Display notifications
    deactivate Core
    
    User->>Frontend: Click notification
    Frontend->>Gateway: POST /api/notifications/{id}/read
    activate Gateway
    Gateway->>Core: Mark as read
    deactivate Gateway
    
    activate Core
    Core->>DB: UPDATE notifications<br/>SET isRead = true, readAt = NOW()
    activate DB
    DB-->>Core: Updated
    deactivate DB
    
    Core-->>Gateway: Success
    Gateway-->>Frontend: Update UI
    deactivate Core
    
    Frontend-->>User: Notification marked as read
```

### Giải thích chi tiết

**Bước 1: Background Task kiểm tra schedules**
- Core Service chạy scheduler mỗi giờ
- CheckCareSchedules() function
- Kiểm tra xem có plant nào cần chăm sóc hôm nay không

**Bước 2: Lấy danh sách plants**
- Query database: SELECT plants WHERE nextCareDate <= TODAY
- Lấy tất cả plants cần chăm sóc

**Bước 3: Kiểm tra user settings**
- Cho mỗi plant: lấy owner (userId)
- Kiểm tra UserNotificationSetting
- Xem user có bật notifications không

**Bước 4: Tạo notification**
- Nếu user bật: tạo notification record
- Title: "Time to water [plant_name]"
- Message: "Your [plant_name] needs watering today"
- Type: 'care_reminder'

**Bước 5a: Nếu user online**
- SignalR NotificationHub gửi WebSocket push
- User nhận real-time toast notification
- Ngay lập tức trên app

**Bước 5b: Nếu user offline**
- Notification lưu trong database
- Khi user login lần sau: lấy tất cả unread notifications
- Hiển thị trong notification center

**Bước 6: User mở app**
- Frontend call GET `/api/notifications`
- Lấy tất cả unread notifications

**Bước 7: Core trả notifications**
- Query database: SELECT unread notifications
- Sắp xếp theo createdAt DESC (mới nhất trước)
- Trả về list

**Bước 8: Frontend hiển thị**
- Display notifications trong UI
- User nhấn vào notification

**Bước 9: Mark as read**
- User click notification
- Frontend gửi POST `/api/notifications/{id}/read`

**Bước 10: Update database**
- Core update: isRead = true, readAt = NOW()
- Notification marked as read

**Bước 11: UI update**
- Frontend update notification status
- Notification không còn trong unread list

---

## 9. Get Care Schedule Flow

### Diagram
```mermaid
sequenceDiagram
    participant User
    participant Gateway as API Gateway
    participant Core as Core Service
    participant AI as AI Service
    participant DB as PostgreSQL
    
    User->>Gateway: GET /api/care/{plantId}/schedule<br/>+ JWT
    
    activate Gateway
    Gateway->>Core: Verify JWT & forward
    deactivate Gateway
    
    activate Core
    Core->>Core: Extract userId
    Core->>DB: SELECT plant WHERE<br/>id = plantId AND userId = userId
    activate DB
    DB-->>Core: Plant + PlantSpecies
    deactivate DB
    
    alt Plant not found
        Core-->>Gateway: 404 Not Found
        Gateway-->>User: Plant not found
    else Plant found
        Core->>DB: SELECT recent care_logs<br/>WHERE plantId<br/>ORDER BY careDate DESC<br/>LIMIT 20
        activate DB
        DB-->>Core: Recent care history
        deactivate DB
        
        Core->>Core: Analyze care history<br/>Calculate frequencies
        
        Core->>Core: Get base schedule from PlantSpecies<br/>watering_frequency, light, temperature
        
        Core->>Core: Build schedule object<br/>{
        Note over Core: nextWaterDate = lastWaterDate + frequency<br/>nextFertilizeDate = ...<br/>nextPruneDate = ...
        Core->>Core: }
        
        alt Request AI recommendations
            Core->>AI: GetCareAdvice(plantId)<br/>gRPC call
            activate AI
            AI->>AI: Analyze plant history<br/>Current conditions
            AI->>AI: Generate recommendations
            AI-->>Core: AI advice + adjustments
            deactivate AI
            
            Core->>Core: Merge AI recommendations<br/>with base schedule
        end
        
        Core->>Core: Build response DTO<br/>CareScheduleDto {
        Note over Core: nextWateringDate,<br/>nextFertilizingDate,<br/>nextPruningDate,<br/>specialNotes,<br/>aiRecommendations
        Core->>Core: }
        
        Core-->>Gateway: 200 OK<br/>CareScheduleDto
        Gateway-->>User: Care schedule displayed
    end
```

### Giải thích chi tiết

**Bước 1: User yêu cầu care schedule**
- User click "View Care Schedule" cho một plant
- GET `/api/care/{plantId}/schedule`

**Bước 2: Xác thực & lấy plant**
- Gateway verify JWT
- Core extract userId từ JWT
- Query plant: chắc chắn là của user

**Bước 3a: Plant không tìm thấy**
- Trả 404 Not Found

**Bước 3b: Plant tìm thấy**
- Lấy thông tin plant + species

**Bước 4: Lấy lịch sử chăm sóc**
- Query recent care_logs (20 lần gần nhất)
- Xem user chăm sóc cây bao nhiêu lần
- Xem frequency thực tế

**Bước 5: Phân tích frequency**
- Dựa trên lịch sử care_logs
- Tính trung bình khoảng cách giữa các lần chăm sóc
- Ví dụ: nếu tưới nước 5 lần trong 20 ngày → ~4 ngày 1 lần

**Bước 6: Lấy base schedule từ species**
- PlantSpecies có thông tin:
  - watering_frequency_days (ví dụ 4)
  - light_requirement (full sun, partial shade)
  - optimal_temperature (18-25°C)
  - optimal_humidity (50-70%)

**Bước 7: Tính schedule**
- Nếu lần tưới gần nhất: 5/7
- nextWateringDate = 5/7 + 4 days = 9/7
- Tương tự cho fertilizing, pruning, etc.

**Bước 8a: Nếu request AI recommendations**
- Call AI Service qua gRPC
- GetCareAdvice(plantId)
- AI phân tích: lịch sử care, condition current
- Trả về recommendations

**Bước 8b: Merge recommendations**
- Nếu AI suggest "increase watering" → adjust schedule
- Nếu AI suggest "reduce fertilizer" → adjust

**Bước 9: Build response DTO**
- CareScheduleDto chứa:
  - nextWateringDate
  - nextFertilizingDate
  - nextPruningDate
  - specialNotes ("Plant looks healthy", "Watch for pests")
  - aiRecommendations (nếu có)

**Bước 10: Phản hồi**
- Trả 200 OK
- Gửi CareScheduleDto
- User thấy lịch chăm sóc chi tiết

---

## 10. Expert Rating Flow

### Diagram
```mermaid
sequenceDiagram
    participant User
    participant Gateway as API Gateway
    participant Core as Core Service
    participant DB as PostgreSQL
    
    User->>Gateway: POST /api/experts/{expertId}/rate<br/>{rating, comment}<br/>+ JWT
    
    activate Gateway
    Gateway->>Core: Verify JWT & forward
    deactivate Gateway
    
    activate Core
    Core->>Core: Extract userId from JWT
    Core->>Core: Validate rating<br/>(1-5 stars)
    Core->>Core: Validate comment<br/>(max 500 chars)
    
    alt Validation failed
        Core-->>Gateway: 400 Bad Request
        Gateway-->>User: Invalid input
    else Validation passed
        Core->>DB: SELECT expert_profiles<br/>WHERE id = expertId
        activate DB
        DB-->>Core: Expert profile or null
        deactivate DB
        
        alt Expert not found
            Core-->>Gateway: 404 Not Found
            Gateway-->>User: Expert not found
        else Expert found
            Core->>DB: SELECT consultations<br/>WHERE userId = userId<br/>AND expertId = expertId<br/>AND status = 'resolved'
            activate DB
            DB-->>Core: List consultations
            deactivate DB
            
            alt No resolved consultation found
                Core-->>Gateway: 403 Forbidden<br/>"Must complete consultation first"
                Gateway-->>User: Cannot rate expert
            else Consultation exists
                Core->>DB: INSERT INTO expert_ratings
                activate DB
                DB->>DB: Create rating record<br/>expertId, userId, consultationId<br/>rating, comment, ratedAt
                DB-->>Core: Rating saved
                deactivate DB
                
                Core->>Core: Calculate new average rating<br/>SELECT AVG(rating)<br/>FROM expert_ratings<br/>WHERE expertId = expertId
                
                Core->>DB: UPDATE expert_profiles<br/>SET averageRating = new_avg
                activate DB
                DB-->>Core: Updated
                deactivate DB
                
                Core-->>Gateway: 201 Created<br/>{ratingId, newAverageRating}
                Gateway-->>User: Rating submitted successfully
            end
        end
    end
```

### Giải thích chi tiết

**Bước 1: User rating expert**
- Sau khi consultation resolved
- User click "Rate Expert"
- Form: rating (1-5 stars), comment

**Bước 2: Gateway xác thực**
- Verify JWT
- Chuyển tiếp request

**Bước 3: Validate input**
- Rating phải từ 1-5
- Comment max 500 ký tự
- Nếu invalid: 400 Bad Request

**Bước 4: Tìm expert**
- Query expert_profiles WHERE id = expertId
- Kiểm tra expert tồn tại

**Bước 5a: Expert không tồn tại**
- Trả 404 Not Found

**Bước 5b: Expert tồn tại**
- Kiểm tra xem user có consultation resolved với expert này không
- Query consultations WHERE userId = userId AND expertId = expertId AND status = 'resolved'

**Bước 6a: Không có consultation resolved**
- Trả 403 Forbidden
- Message: "Must complete consultation first"
- Prevent user rating expert mà họ chưa work with

**Bước 6b: Có consultation resolved**
- User đã work với expert, có quyền rating
- INSERT INTO expert_ratings
- Lưu: expertId, userId, consultationId, rating, comment, ratedAt

**Bước 7: Tính average rating mới**
- Query: SELECT AVG(rating) FROM expert_ratings WHERE expertId = expertId
- Tính trung bình rating mới

**Bước 8: Update expert profile**
- UPDATE expert_profiles SET averageRating = new_avg
- Cập nhật profile rating

**Bước 9: Phản hồi**
- Trả 201 Created
- Gửi: ratingId, newAverageRating
- User thấy rating đã lưu

---

## 11. Refresh Token Flow

### Diagram
```mermaid
sequenceDiagram
    participant User
    participant Frontend as Frontend/Mobile
    participant Gateway as API Gateway
    participant IAM as IAM Service
    participant DB as PostgreSQL
    participant JWT as JWT Generator
    
    Note over Frontend: Access token will expire in 15 min
    
    Frontend->>Frontend: Detect token expiry<br/>or 401 response
    
    alt If 401 Unauthorized
        Frontend->>Gateway: Any request with expired JWT
        activate Gateway
        Gateway->>IAM: Validate JWT
        IAM-->>IAM: JWT expired
        IAM-->>Gateway: 401 Unauthorized
        Gateway-->>Frontend: 401 response
        deactivate Gateway
    end
    
    Frontend->>Frontend: Check refresh token<br/>in localStorage
    
    alt Refresh token not found
        Frontend-->>User: Redirect to login
    else Refresh token found
        Frontend->>Gateway: POST /api/auth/refresh-token<br/>{refreshToken}
        
        activate Gateway
        Gateway->>IAM: Forward refresh token request
        deactivate Gateway
        
        activate IAM
        IAM->>DB: SELECT refresh_tokens<br/>WHERE token = refreshToken
        activate DB
        DB-->>IAM: Token record or null
        deactivate DB
        
        alt Token not found
            IAM-->>Gateway: 401 Unauthorized
            Gateway-->>Frontend: Invalid refresh token
            Frontend-->>User: Redirect to login
        else Token found
            IAM->>IAM: Check if token expired
            IAM->>IAM: Check if token is revoked
            
            alt Token expired or revoked
                IAM->>DB: UPDATE refresh_tokens<br/>SET isRevoked = true
                activate DB
                DB-->>IAM: Updated
                deactivate DB
                
                IAM-->>Gateway: 401 Unauthorized
                Gateway-->>Frontend: Refresh token expired
                Frontend-->>User: Redirect to login
            else Token valid
                IAM->>DB: SELECT user<br/>WHERE id = (from refresh token)
                activate DB
                DB-->>IAM: User record
                deactivate DB
                
                IAM->>JWT: GenerateNewToken(userId, email, roles)
                activate JWT
                JWT-->>IAM: New accessToken, new refreshToken
                deactivate JWT
                
                IAM->>DB: INSERT INTO refresh_tokens<br/>(new refresh token)
                activate DB
                DB-->>IAM: Saved
                deactivate DB
                
                IAM->>DB: UPDATE refresh_tokens<br/>SET isRevoked = true<br/>WHERE token = old_refreshToken
                activate DB
                DB-->>IAM: Old token revoked
                deactivate DB
                
                IAM-->>Gateway: 200 OK<br/>{accessToken, refreshToken}
                Gateway-->>Frontend: New tokens
                
                Frontend->>Frontend: Update localStorage<br/>Store new tokens
                Frontend->>Frontend: Continue previous request<br/>with new accessToken
                Frontend-->>User: Request completed
            end
        end
    end
```

### Giải thích chi tiết

**Bước 1: Frontend phát hiện token hết hạn**
- Access token có expiry time (thường 15 phút)
- Hoặc API trả 401 Unauthorized

**Bước 2a: Nếu 401**
- Frontend nhận 401 response
- Biết access token hết hạn

**Bước 2b: Kiểm tra refresh token**
- Frontend kiểm tra localStorage
- Xem có refresh token không (lưu khi login)

**Bước 3a: Không có refresh token**
- Redirect tới login page
- User phải login lại

**Bước 3b: Có refresh token**
- Frontend gửi POST `/api/auth/refresh-token`
- Body: {refreshToken}

**Bước 4: IAM tìm refresh token**
- Query database: SELECT WHERE token = refreshToken
- Kiểm tra token tồn tại

**Bước 5a: Token không tìm thấy**
- Trả 401 Unauthorized
- Frontend redirect to login

**Bước 5b: Token tìm thấy**
- Kiểm tra token có hết hạn không
- Kiểm tra token có bị revoke không

**Bước 6a: Token hết hạn hoặc bị revoke**
- Revoke token (set isRevoked = true)
- Trả 401
- Frontend redirect to login

**Bước 6b: Token still valid**
- Lấy user info từ database
- JWT Generator tạo accessToken mới
- JWT Generator tạo refreshToken mới

**Bước 7: Lưu new refresh token**
- INSERT INTO refresh_tokens
- Lưu new token

**Bước 8: Revoke old refresh token**
- UPDATE refresh_tokens SET isRevoked = true
- Để security: old token không dùng được nữa

**Bước 9: Trả new tokens**
- IAM trả 200 OK
- Gửi: new accessToken, new refreshToken

**Bước 10: Frontend cập nhật**
- Lưu new tokens vào localStorage
- Tiếp tục request trước đó
- Dùng new accessToken

**Bước 11: Request completed**
- User không cần login lại
- Seamless experience

---

## 12. Error Handling Flows

### 12.1 Unauthorized Access Flow

```mermaid
sequenceDiagram
    participant User
    participant Frontend as Frontend
    participant Gateway as API Gateway
    participant Service as Microservice
    
    User->>Frontend: Make request
    Frontend->>Gateway: POST /api/resource<br/>No Authorization header
    
    activate Gateway
    Gateway->>Gateway: Check Authorization header
    Gateway->>Gateway: Missing JWT token
    Gateway-->>Frontend: 401 Unauthorized<br/>{error: "Missing authorization header"}
    deactivate Gateway
    
    Frontend->>Frontend: Detect 401
    Frontend-->>User: Redirect to login page
    
    alt Or with invalid JWT
        User->>Frontend: Make request
        Frontend->>Gateway: POST /api/resource<br/>Authorization: Bearer INVALID_TOKEN
        
        activate Gateway
        Gateway->>Gateway: Extract JWT
        Gateway->>Gateway: Verify JWT signature<br/>HMAC(payload) != signature
        Gateway-->>Frontend: 401 Unauthorized<br/>{error: "Invalid token"}
        deactivate Gateway
        
        Frontend-->>User: Redirect to login
    end
```

### 12.2 Forbidden Access Flow

```mermaid
sequenceDiagram
    participant User as User A
    participant Frontend as Frontend
    participant Gateway as API Gateway
    participant Core as Core Service
    participant DB as PostgreSQL
    
    Note over User: Try to access User B's plant
    
    User->>Frontend: GET /api/plants/{plant_id}<br/>plant_id = User B's plant
    Frontend->>Gateway: Forward with JWT of User A
    
    activate Gateway
    Gateway->>Core: Verify JWT (User A) & forward
    deactivate Gateway
    
    activate Core
    Core->>Core: Extract userId from JWT = User A
    Core->>DB: SELECT plant WHERE id = plant_id
    activate DB
    DB-->>Core: Plant (userId = User B)
    deactivate DB
    
    Core->>Core: Check: plant.userId == jwt.userId
    Core->>Core: User A != User B
    
    Core-->>Gateway: 403 Forbidden<br/>{error: "Access denied"}
    Gateway-->>Frontend: 403 response
    deactivate Core
    
    Frontend-->>User: "You don't have permission"
```

### 12.3 Validation Error Flow

```mermaid
sequenceDiagram
    participant User
    participant Frontend as Frontend
    participant Gateway as API Gateway
    participant Service as Microservice
    
    User->>Frontend: POST /api/plants<br/>{name: "", speciesId: "invalid_uuid"}
    
    Frontend->>Gateway: Forward invalid data
    activate Gateway
    Gateway->>Service: Forward
    deactivate Gateway
    
    activate Service
    Service->>Service: Validate input
    Service->>Service: Check name is not empty ❌
    Service->>Service: Check speciesId is valid GUID ❌
    
    Service-->>Gateway: 400 Bad Request<br/>{
    Note over Service: errors: [<br/>"Name is required",<br/>"Invalid species ID format"<br/>]
    Service-->>Gateway: }
    
    Gateway-->>Frontend: 400 response
    deactivate Service
    
    Frontend->>Frontend: Parse error response
    Frontend-->>User: Display validation errors<br/>- Name is required<br/>- Invalid species ID format
```

### 12.4 Resource Not Found Flow

```mermaid
sequenceDiagram
    participant User
    participant Frontend as Frontend
    participant Gateway as API Gateway
    participant Core as Core Service
    participant DB as PostgreSQL
    
    User->>Frontend: GET /api/plants/{nonexistent_id}
    Frontend->>Gateway: Forward
    
    activate Gateway
    Gateway->>Core: Verify JWT & forward
    deactivate Gateway
    
    activate Core
    Core->>Core: Extract userId
    Core->>DB: SELECT plant<br/>WHERE id = nonexistent_id<br/>AND userId = userId
    activate DB
    DB->>DB: No record found
    DB-->>Core: null
    deactivate DB
    
    Core->>Core: Check if plant is null
    Core-->>Gateway: 404 Not Found<br/>{error: "Plant not found"}
    deactivate Core
    
    Gateway-->>Frontend: 404 response
    Frontend-->>User: "Plant not found"
```

### 12.5 Service Unavailable Flow

```mermaid
sequenceDiagram
    participant User
    participant Frontend as Frontend
    participant Gateway as API Gateway
    participant Service as Microservice (Down)
    
    User->>Frontend: Make request
    Frontend->>Gateway: Forward
    
    activate Gateway
    Gateway->>Service: Attempt connection
    
    Note over Service: Service is down<br/>Port 5005 not responding
    Service--xGateway: Connection timeout<br/>or refused
    
    Gateway->>Gateway: Retry logic<br/>attempt 1 of 3
    Gateway->>Service: Retry
    Service--xGateway: Still no response
    Gateway->>Gateway: Retry attempt 2 of 3
    Gateway->>Service: Retry
    Service--xGateway: Still no response
    Gateway->>Gateway: Retry attempt 3 of 3
    Gateway->>Service: Retry
    Service--xGateway: Still no response
    
    Gateway-->>Frontend: 503 Service Unavailable<br/>{error: "Service temporarily unavailable"}
    deactivate Gateway
    
    Frontend-->>User: "Server error. Please try again later."
```

### 12.6 Database Connection Error Flow

```mermaid
sequenceDiagram
    participant User
    participant Frontend as Frontend
    participant Gateway as API Gateway
    participant Service as Microservice
    participant DB as PostgreSQL (Down)
    
    User->>Frontend: Make request
    Frontend->>Gateway: Forward
    activate Gateway
    Gateway->>Service: Forward
    deactivate Gateway
    
    activate Service
    Service->>Service: Process request
    Service->>DB: Execute query
    
    Note over DB: PostgreSQL connection failed<br/>DB is down or unreachable
    DB--xService: Connection refused<br/>or timeout
    
    Service->>Service: Exception caught<br/>DbException: "Connection refused"
    Service->>Service: Log error to console
    Service-->>Gateway: 500 Internal Server Error<br/>{error: "Database error"}
    deactivate Service
    
    Gateway-->>Frontend: 500 response
    Frontend-->>User: "Internal server error"
    
    Note over Service: Service logs error<br/>Team gets alerted<br/>Can check logs to debug
```

### 12.7 Concurrent Modification Error Flow

```mermaid
sequenceDiagram
    participant UserA as User A
    participant UserB as User B
    participant Frontend1 as Frontend A
    participant Frontend2 as Frontend B
    participant Gateway as API Gateway
    participant Core as Core Service
    participant DB as PostgreSQL
    
    Note over UserA,UserB: Race condition: Both update same plant
    
    UserA->>Frontend1: Update plant<br/>PUT /api/plants/{id}
    UserB->>Frontend2: Update plant<br/>PUT /api/plants/{id}
    
    Frontend1->>Gateway: Send update A
    Frontend2->>Gateway: Send update B
    
    activate Gateway
    Gateway->>Core: Forward A
    Gateway->>Core: Forward B
    deactivate Gateway
    
    activate Core
    Core->>DB: SELECT plant (version = 1)
    activate DB
    DB-->>Core: Plant (version = 1)
    deactivate DB
    
    Core->>DB: SELECT plant (version = 1)
    activate DB
    DB-->>Core: Plant (version = 1)
    deactivate DB
    
    Core->>DB: UPDATE plant SET ..., version = 2
    activate DB
    DB-->>Core: Success
    deactivate DB
    
    Core->>DB: UPDATE plant SET ..., version = 2<br/>WHERE version = 1
    activate DB
    DB->>DB: No rows updated<br/>(version is now 2)
    DB-->>Core: 0 rows affected
    deactivate DB
    
    Core->>Core: Detect conflict<br/>Rows affected = 0
    Core-->>Gateway: 409 Conflict<br/>{error: "Plant was modified by another user"}
    deactivate Core
    
    Gateway-->>Frontend2: 409 Conflict
    Frontend2-->>UserB: "Plant was modified. Please reload."
    
    UserB->>Frontend2: Click reload
    Frontend2->>Gateway: GET /api/plants/{id}
    Frontend2-->>UserB: Load latest version
```
