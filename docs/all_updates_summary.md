# Báo cáo tổng hợp cập nhật hệ thống (Plant Care Service)

Tài liệu này tổng hợp toàn bộ các thay đổi, cập nhật và tính năng mới đã được triển khai trong hệ thống **Core_Service** và **Gateway_Service** từ đầu cuộc trò chuyện đến nay.

---

## 1. Tính năng Hồ sơ Chuyên gia & Đánh giá theo Phiên tư vấn
Hệ thống chuyển từ đánh giá chung chung sang **đánh giá dựa trên từng phiên tư vấn cụ thể** (mỗi phiên tư vấn chỉ được đánh giá 1 lần duy nhất bởi người dùng đã tạo phiên sau khi phiên hoàn thành) để đảm bảo tính khách quan và chống spam đánh giá.

### Thay đổi Cấu trúc Database (PostgreSQL)
- **Bảng `core.ExpertProfiles`**: Lưu trữ thông tin hồ sơ của chuyên gia.
  - `UserId` (`bigint`): ID người dùng (liên kết với tài khoản chuyên gia bên IAM).
  - `Description` (`text`): Giới thiệu bản thân chuyên gia.
  - `Specialization` (`text`): Lĩnh vực chuyên môn.
  - `AverageRating` (`double precision`): Điểm đánh giá trung bình (mặc định `0.0`).
  - `RatingCount` (`integer`): Tổng số lượt đánh giá (mặc định `0`).
- **Bảng `core.ExpertRatings`**: Lưu chi tiết các đánh giá cho từng phiên tư vấn.
  - `ConsultationRequestId` (`bigint`, Unique Index): ID phiên tư vấn. Đảm bảo mỗi phiên chỉ được đánh giá tối đa một lần.
  - `UserId` (`bigint`): ID người dùng thực hiện đánh giá.
  - `ExpertId` (`bigint`): ID chuyên gia nhận đánh giá.
  - `RatingScore` (`integer`): Điểm số đánh giá (từ 1 đến 5).
  - `Comment` (`text`): Nội dung nhận xét/góp ý.
  - `CreatedAt` (`timestamp without time zone`): Thời điểm đánh giá.

### Các File Đã Thay Đổi / Thêm Mới
- [Entities.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Domain/Entities/Entities.cs): Định nghĩa thực thể `ExpertProfile` và `ExpertRating`.
- [IRepositories.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Domain/Interfaces/IRepositories.cs): Khai báo `IExpertProfileRepository` và `IExpertRatingRepository`.
- [CoreDbContext.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Infrastructure/Data/CoreDbContext.cs): Đăng ký các `DbSet` mới và cấu hình khóa duy nhất (Unique Index) cho cột `ConsultationRequestId` trong bảng `ExpertRatings`.
- [Repositories.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Infrastructure/Repositories/Repositories.cs): Triển khai các phương thức đọc/ghi dữ liệu cho Expert Profile & Rating.
- [IServices.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Application/Interfaces/IServices.cs): Định nghĩa `IExpertService` và bổ sung các repo vào `IUnitOfWork`.
- [UnitOfWork.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Infrastructure/UnitOfWork.cs): Tích hợp hai repository mới vào Unit of Work.
- **[NEW]** [ExpertDtos.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Application/DTOs/ExpertDtos.cs): Tạo mới các DTO như `ExpertProfileDto`, `ExpertRatingDto`, `UpdateExpertProfileRequest`, `RateExpertRequest`.
- **[NEW]** [ExpertService.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Application/Services/ExpertService.cs): Xử lý tính toán logic rating (tự động cập nhật `AverageRating` và `RatingCount` khi có rating mới), kiểm tra gRPC để điền thông tin hiển thị chuyên gia từ IAM_Service.
- [DependencyInjection.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Api/Extensions/DependencyInjection.cs): Đăng ký `IExpertService`.
- **[NEW]** [ExpertsController.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Api/Controllers/ExpertsController.cs): Cung cấp REST endpoints cho hồ sơ và rating của chuyên gia.
- [ConsultationControllers.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Api/Controllers/ConsultationControllers.cs): Bổ sung API `POST /api/consultations/{id}/rate` cho phép đánh giá chuyên gia kèm các điều kiện kiểm tra (phải là người tạo phiên tư vấn, trạng thái phiên phải là `Completed`, và chưa được đánh giá trước đó).
- **[NEW] Migration `AddExpertProfileAndRating`**: Đã khởi tạo và áp dụng cập nhật cấu trúc database thành công.

### Danh Sách REST Endpoints Mới
| Phương thức | Đường dẫn API | Mô tả | Quyền truy cập |
|---|---|---|---|
| **GET** | `/api/experts` | Lấy danh sách hồ sơ tất cả chuyên gia | Đã đăng nhập |
| **GET** | `/api/experts/{id}/profile` | Xem chi tiết hồ sơ chuyên gia theo `UserId` | Đã đăng nhập |
| **GET** | `/api/experts/{id}/ratings` | Xem danh sách đánh giá của chuyên gia | Đã đăng nhập |
| **PUT** | `/api/experts/profile` | Cập nhật thông tin hồ sơ của chuyên gia hiện tại | Vai trò `Expert` |
| **POST** | `/api/consultations/{id}/rate` | Đánh giá chuyên gia dựa trên phiên tư vấn `{id}` | Người tạo phiên tư vấn |

---

## 2. Hệ Thống Trò Chuyện Thời Gian Thực (Real-Time Chat)
Thay thế hoàn toàn dữ liệu chat giả lập bằng cách xây dựng hệ thống SignalR Hub giúp truyền tải tin nhắn tức thời qua kết nối song công (WebSocket), đồng thời lưu trữ lịch sử tin nhắn vào database.

### Thay đổi Cấu trúc Database (PostgreSQL)
- **Bảng `core.ChatMessages`**: Lưu lịch sử hội thoại của các phiên tư vấn.
  - `ConsultationRequestId` (`bigint`): ID phiên tư vấn tương ứng với phòng chat.
  - `SenderId` (`bigint`): ID người gửi tin nhắn.
  - `Content` (`text`): Nội dung tin nhắn dạng văn bản.
  - `AttachmentUrl` (`text`): Đường dẫn ảnh đính kèm (nếu có).
  - `CreatedAt` (`timestamp without time zone`): Thời gian gửi tin nhắn.
  - `IsRead` (`boolean`): Trạng thái tin nhắn đã được bên kia đọc hay chưa.
- **Index cấu hình**: Composite index trên `(ConsultationRequestId, CreatedAt)` giúp tối ưu hóa tốc độ tải lịch sử tin nhắn phân trang.

### Các File Đã Thay Đổi / Thêm Mới
- [Entities.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Domain/Entities/Entities.cs): Bổ sung thực thể `ChatMessage`.
- [IRepositories.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Domain/Interfaces/IRepositories.cs): Khai báo `IChatMessageRepository` với các phương thức tải tin nhắn phân trang, lưu tin nhắn, và cập nhật trạng thái đã đọc.
- [CoreDbContext.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Infrastructure/Data/CoreDbContext.cs): Đăng ký `DbSet<ChatMessage>` và cấu hình chỉ mục cho hiệu năng cao.
- [Repositories.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Infrastructure/Repositories/Repositories.cs): Triển khai repository xử lý logic truy vấn tin nhắn và đánh dấu đã đọc.
- [IServices.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Application/Interfaces/IServices.cs): Khai báo `IChatService` và cập nhật `IUnitOfWork`.
- [UnitOfWork.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Infrastructure/UnitOfWork.cs): Tích hợp `ChatMessageRepository`.
- **[NEW]** [ChatDtos.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Application/DTOs/ChatDtos.cs): Định nghĩa các cấu trúc dữ liệu `ChatMessageDto` và `SendMessageRequest`.
- **[NEW]** [ChatService.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Application/Services/ChatService.cs): Triển khai nghiệp vụ kiểm tra quyền hạn (chỉ User tạo phiên hoặc Expert được giao phiên mới có quyền tham gia chat) và lấy thông tin người gửi qua gRPC IAM_Service.
- **[NEW]** [ChatHub.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Api/Hubs/ChatHub.cs): SignalR Hub định nghĩa giao thức WebSocket kết nối, lắng nghe gửi tin nhắn và broadcast đến toàn bộ thành viên trong phòng chat.
- **[NEW]** [ChatsController.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Api/Controllers/ChatsController.cs): Cung cấp các API HTTP cho việc tải lịch sử và đánh dấu đã đọc.
- [DependencyInjection.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Api/Extensions/DependencyInjection.cs): Bổ sung `services.AddSignalR()` và đăng ký `IChatService`.
- [Program.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Core_Service/PlantCare.Core.Api/Program.cs): Đăng ký endpoint Hub SignalR tại `/hubs/chat` và cấu hình CORS hỗ trợ credentials cho WebSocket.
- **[NEW] Migration `AddChatMessages`**: Đã tạo và cập nhật cấu trúc database thành công.

### Danh Sách Endpoints Trò Chuyện
| Phương thức | Đường dẫn API | Mô tả | Quyền truy cập |
|---|---|---|---|
| **GET** | `/api/chats/{consultationId}/messages` | Lấy lịch sử chat phân trang (mặc định 20 tin nhắn gần nhất) | Thành viên phiên tư vấn |
| **PUT** | `/api/chats/{consultationId}/read` | Đánh dấu tất cả tin nhắn trong phiên là đã đọc | Thành viên phiên tư vấn |
| **WebSocket** | `/hubs/chat` | Endpoint kết nối SignalR Hub thực tế | Thành viên phiên tư vấn |

#### Các SignalR Hub Client Methods & Events:
1. **JoinConsultation(long consultationId)**: Gọi sau khi kết nối WebSocket thành công để tham gia phòng chat của phiên tư vấn.
2. **LeaveConsultation(long consultationId)**: Gọi khi đóng giao diện chat để thoát khỏi phòng chat.
3. **SendMessage(long consultationId, SendMessageRequest request)**: Gửi tin nhắn mới qua WebSocket (không cần gọi qua REST API nữa).
4. **ReceiveMessage**: Sự kiện mà Client cần lắng nghe để nhận tin nhắn mới được broadcast từ server theo thời gian thực:
   ```json
   {
     "id": 1,
     "consultationRequestId": 10,
     "senderId": 2,
     "senderName": "Nguyễn Văn A",
     "senderAvatarUrl": "http://...",
     "content": "Chào chuyên gia!",
     "attachmentUrl": null,
     "createdAt": "2026-06-23T08:00:00Z",
     "isRead": false
   }
   ```

---

## 3. Cập nhật Gateway định tuyến (`Gateway_Service`)
Để Client (Mobile App) có thể gọi các API mới thông qua địa chỉ Gateway duy nhất mà không bị lỗi phân tán hoặc lỗi CORS, file [GatewayService.cs](file:///c:/Study/FPT/Ky8/PRM/Plant_Care/PRM_Plant_BE_Microservice/Gateway_Service/PlantCare.Gateway.Infrastructure/Services/GatewayService.cs) đã được cập nhật bổ sung các quy tắc định tuyến:
- Chuyển tiếp các request HTTP `/chats/**` sang `Core_Service`.
- Chuyển tiếp các request HTTP `/experts/**` sang `Core_Service`.
- Chuyển tiếp các request HTTP `/consultations/{id}/rate` sang `Core_Service`.
- Cho phép chuyển đổi giao thức kết nối WebSocket (`ws://` và `wss://`) qua đường dẫn `/hubs/chat` trực tiếp tới `Core_Service`.

---

## 4. Kiểm tra Độ Chính xác & Build Hệ thống
Sau khi hoàn tất toàn bộ mã nguồn của cả 2 tính năng, chúng tôi đã tiến hành biên dịch và xác minh hệ thống:
1. **Build mã nguồn backend**:
   - Lệnh thực thi: `dotnet build Core_Service`
   - Kết quả: **Thành công 100% (0 lỗi, 0 cảnh báo)**.
2. **Cập nhật Database**:
   - Hai bản Migration `AddExpertProfileAndRating` và `AddChatMessages` đã được áp dụng thành công lên cơ sở dữ liệu PostgreSQL cục bộ. Cấu trúc bảng và các ràng buộc index hoạt động đúng chuẩn.

---

## 5. Hướng Dẫn Tích Hợp Cho Flutter Frontend (Mobile App)
Để giao diện ứng dụng di động Flutter hoạt động thực tế với backend mới thay vì dùng simulation, nhà phát triển ứng dụng cần thực hiện:

1. **Cài đặt thư viện SignalR**:
   - Thêm thư viện `signalr_netcore` (hoặc `signalr_client` phù hợp) vào file `pubspec.yaml` của dự án Flutter.
2. **Luồng tải lịch sử tin nhắn**:
   - Khi người dùng bấm vào một phiên tư vấn trên App, gửi request HTTP:
     `GET /api/chats/{consultationId}/messages?page=1&pageSize=20`
   - Hiển thị danh sách lịch sử tin nhắn đã tải lên khung giao diện chat.
3. **Kết nối thời gian thực**:
   - Khởi tạo kết nối SignalR Hub:
     ```dart
     final hubConnection = HubConnectionBuilder()
         .withUrl("ws://<your-gateway-ip>:<port>/hubs/chat", 
             options: HttpConnectionOptions(
                 accessTokenFactory: () async => "BEARER_TOKEN_HERE"
             ))
         .build();
     await hubConnection.start();
     ```
   - Sau khi kết nối thành công, lập tức gửi lệnh tham gia nhóm chat:
     ```dart
     await hubConnection.invoke("JoinConsultation", args: [consultationId]);
     ```
   - Đăng ký lắng nghe sự kiện nhận tin nhắn thời gian thực:
     ```dart
     hubConnection.on("ReceiveMessage", (arguments) {
         final messageJson = arguments[0];
         // Thêm tin nhắn mới này vào danh sách tin nhắn trên màn hình UI
     });
     ```
4. **Gửi tin nhắn**:
   - Thay thế việc giả lập phản hồi cũ bằng cách gọi hàm của SignalR Hub khi người dùng bấm gửi:
     ```dart
     await hubConnection.invoke("SendMessage", args: [
         consultationId,
         {
             "content": "Nội dung tin nhắn từ client",
             "attachmentUrl": null
         }
     ]);
     ```
5. **Dọn dẹp kết nối**:
   - Khi người dùng thoát màn hình chat:
     ```dart
     await hubConnection.invoke("LeaveConsultation", args: [consultationId]);
     await hubConnection.stop();
     ```
