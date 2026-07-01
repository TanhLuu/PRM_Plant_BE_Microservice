# PlantCare Microservices - API Documentation

**Version**: 1.0  
**Last Updated**: 2026-07-01  
**Status**: Production Ready

---

## 📚 Table of Contents

1. [Overview](#overview)
2. [Authentication](#authentication)
3. [IAM Service API](#iam-service-api)
4. [Core Service API](#core-service-api)
5. [AI Service API](#ai-service-api)
6. [Gateway Service](#gateway-service)
7. [Common Response Formats](#common-response-formats)
8. [Error Codes](#error-codes)
9. [Rate Limiting](#rate-limiting)
10. [WebSocket APIs](#websocket-apis)

---

## Overview

### Base URLs

| Service | Base URL | Port | Environment |
|---------|----------|------|-------------|
| API Gateway | `http://localhost:52020` | 52020 | Development |
| API Gateway | `https://api.plantcare.com` | 443 | Production |
| IAM Service | `http://iam-service:5004` | 5004 | Internal (via Gateway) |
| Core Service | `http://core-service:5005` | 5005 | Internal (via Gateway) |
| AI Service | `http://ai-service:5006` | 5006 | Internal (via Gateway) |

### API Protocol

- **Protocol**: REST (HTTP/HTTPS)
- **Request Format**: JSON
- **Response Format**: JSON
- **Real-time**: WebSocket via SignalR
- **Inter-service**: gRPC

### Client Libraries

```bash
# JavaScript/TypeScript
npm install axios

# C#/.NET
nuget install RestSharp

# Python
pip install requests
```

---

## Authentication

### JWT Token Format

All authenticated endpoints require a JWT token in the Authorization header:

```
Authorization: Bearer <JWT_TOKEN>
```

### JWT Token Structure

```json
{
  "sub": "550e8400-e29b-41d4-a716-446655440000",
  "email": "user@example.com",
  "roles": ["user", "expert"],
  "iat": 1688169600,
  "exp": 1688170800,
  "iss": "plantcare-iam",
  "aud": "plantcare-api"
}
```

### Token Expiry

- **Access Token**: 30 minutes
- **Refresh Token**: 7 days

### Refreshing Token

```http
POST /api/auth/refresh-token HTTP/1.1
Host: api.plantcare.com
Content-Type: application/json

{
  "refreshToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
}
```

---

## IAM Service API

**Base URL**: `/api/auth` (via Gateway)

### Authentication Endpoints

#### 1. User Registration

**Endpoint**: `POST /api/auth/register`

**Description**: Register a new user account

**Request Body**:
```json
{
  "email": "john.doe@example.com",
  "password": "SecurePassword123!",
  "fullName": "John Doe"
}
```

**Response** (201 Created):
```json
{
  "success": true,
  "message": "User registered successfully. Check email for verification.",
  "data": {
    "userId": "550e8400-e29b-41d4-a716-446655440000",
    "email": "john.doe@example.com",
    "fullName": "John Doe",
    "createdAt": "2026-07-01T10:30:00Z"
  }
}
```

**Error Responses**:
- `400 Bad Request` - Invalid input (weak password, invalid email)
- `409 Conflict` - Email already registered

**Validation Rules**:
- Email: Valid email format
- Password: Min 8 chars, at least 1 uppercase, 1 number, 1 special char
- FullName: 2-100 characters

---

#### 2. User Login

**Endpoint**: `POST /api/auth/login`

**Description**: Authenticate user and get JWT tokens

**Request Body**:
```json
{
  "email": "john.doe@example.com",
  "password": "SecurePassword123!"
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Login successful",
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "refreshToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "expiresIn": 1800,
    "tokenType": "Bearer",
    "user": {
      "userId": "550e8400-e29b-41d4-a716-446655440000",
      "email": "john.doe@example.com",
      "fullName": "John Doe",
      "isEmailVerified": true,
      "roles": ["user"]
    }
  }
}
```

**Error Responses**:
- `401 Unauthorized` - Invalid email or password
- `403 Forbidden` - Email not verified yet

---

#### 3. Verify Email

**Endpoint**: `POST /api/auth/verify-email`

**Description**: Verify user email with verification code

**Request Body**:
```json
{
  "email": "john.doe@example.com",
  "code": "123456"
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Email verified successfully",
  "data": {
    "verified": true
  }
}
```

**Error Responses**:
- `400 Bad Request` - Invalid verification code
- `404 Not Found` - User not found

---

#### 4. Refresh Token

**Endpoint**: `POST /api/auth/refresh-token`

**Description**: Get new access token using refresh token

**Request Body**:
```json
{
  "refreshToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "refreshToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "expiresIn": 1800
  }
}
```

**Error Responses**:
- `401 Unauthorized` - Invalid or expired refresh token

---

### User Management Endpoints

#### 5. Get User Profile

**Endpoint**: `GET /api/users/profile`

**Authentication**: Required (Bearer Token)

**Description**: Get current user profile

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "userId": "550e8400-e29b-41d4-a716-446655440000",
    "email": "john.doe@example.com",
    "fullName": "John Doe",
    "phoneNumber": "+1234567890",
    "isEmailVerified": true,
    "createdAt": "2026-01-15T08:00:00Z",
    "updatedAt": "2026-07-01T10:30:00Z"
  }
}
```

---

#### 6. Update User Profile

**Endpoint**: `PUT /api/users/profile`

**Authentication**: Required

**Description**: Update user profile information

**Request Body**:
```json
{
  "fullName": "John Doe Updated",
  "phoneNumber": "+1987654321"
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Profile updated successfully",
  "data": {
    "userId": "550e8400-e29b-41d4-a716-446655440000",
    "email": "john.doe@example.com",
    "fullName": "John Doe Updated",
    "phoneNumber": "+1987654321",
    "updatedAt": "2026-07-01T11:00:00Z"
  }
}
```

---

#### 7. Change Password

**Endpoint**: `POST /api/users/change-password`

**Authentication**: Required

**Description**: Change user password

**Request Body**:
```json
{
  "oldPassword": "SecurePassword123!",
  "newPassword": "NewSecurePassword456!"
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Password changed successfully"
}
```

**Error Responses**:
- `400 Bad Request` - Old password incorrect or weak new password

---

#### 8. Resend Verification Code

**Endpoint**: `POST /api/auth/resend-verification`

**Description**: Resend verification code to email

**Request Body**:
```json
{
  "email": "john.doe@example.com"
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Verification code sent to email"
}
```

---

## Core Service API

**Base URL**: `/api` (via Gateway)

### Plant Management Endpoints

#### 1. Get All User Plants

**Endpoint**: `GET /api/plants`

**Authentication**: Required

**Description**: Get all plants owned by current user

**Query Parameters**:
- `page` (optional): Page number (default: 1)
- `pageSize` (optional): Items per page (default: 10)
- `sortBy` (optional): Sort field (default: createdAt)
- `sortOrder` (optional): asc or desc (default: desc)

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "plantId": "660f5400-e29b-41d4-a716-446655440000",
        "name": "Monstera",
        "species": {
          "speciesId": "770e8400-e29b-41d4-a716-446655440000",
          "name": "Monstera Deliciosa",
          "scientificName": "Monstera deliciosa"
        },
        "location": "Living Room",
        "plantedDate": "2026-01-15",
        "plantHeight": 45,
        "humidity": 65,
        "temperature": 22,
        "createdAt": "2026-01-15T08:00:00Z",
        "updatedAt": "2026-07-01T10:30:00Z"
      }
    ],
    "pagination": {
      "page": 1,
      "pageSize": 10,
      "totalItems": 25,
      "totalPages": 3
    }
  }
}
```

---

#### 2. Create Plant

**Endpoint**: `POST /api/plants`

**Authentication**: Required

**Description**: Create a new plant

**Request Body**:
```json
{
  "name": "My Monstera",
  "speciesId": "770e8400-e29b-41d4-a716-446655440000",
  "location": "Living Room",
  "plantedDate": "2026-01-15"
}
```

**Response** (201 Created):
```json
{
  "success": true,
  "message": "Plant created successfully",
  "data": {
    "plantId": "660f5400-e29b-41d4-a716-446655440000",
    "name": "My Monstera",
    "speciesId": "770e8400-e29b-41d4-a716-446655440000",
    "location": "Living Room",
    "plantedDate": "2026-01-15",
    "createdAt": "2026-07-01T10:30:00Z"
  }
}
```

**Validation**:
- `name`: Required, 1-100 characters
- `speciesId`: Required, valid GUID
- `location`: Optional, max 100 characters
- `plantedDate`: Optional, ISO 8601 format

---

#### 3. Get Plant Details

**Endpoint**: `GET /api/plants/{plantId}`

**Authentication**: Required

**Path Parameters**:
- `plantId`: Plant ID (GUID)

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "plantId": "660f5400-e29b-41d4-a716-446655440000",
    "name": "My Monstera",
    "species": {
      "speciesId": "770e8400-e29b-41d4-a716-446655440000",
      "name": "Monstera Deliciosa",
      "scientificName": "Monstera deliciosa",
      "watering_frequency": 4,
      "light_requirement": "bright_indirect",
      "optimal_temperature": 22,
      "optimal_humidity": 65
    },
    "location": "Living Room",
    "plantedDate": "2026-01-15",
    "plantHeight": 45,
    "humidity": 65,
    "temperature": 22,
    "createdAt": "2026-01-15T08:00:00Z",
    "updatedAt": "2026-07-01T10:30:00Z"
  }
}
```

**Error Responses**:
- `404 Not Found` - Plant not found
- `403 Forbidden` - Not plant owner

---

#### 4. Update Plant

**Endpoint**: `PUT /api/plants/{plantId}`

**Authentication**: Required

**Description**: Update plant information

**Request Body**:
```json
{
  "name": "My Monstera Updated",
  "location": "Bedroom",
  "plantHeight": 50,
  "humidity": 70,
  "temperature": 23
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Plant updated successfully",
  "data": {
    "plantId": "660f5400-e29b-41d4-a716-446655440000",
    "name": "My Monstera Updated",
    "location": "Bedroom",
    "plantHeight": 50,
    "humidity": 70,
    "temperature": 23,
    "updatedAt": "2026-07-01T11:00:00Z"
  }
}
```

---

#### 5. Delete Plant

**Endpoint**: `DELETE /api/plants/{plantId}`

**Authentication**: Required

**Description**: Delete a plant

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Plant deleted successfully"
}
```

---

### Plant Species Endpoints

#### 6. Get All Plant Species

**Endpoint**: `GET /api/species`

**Authentication**: Optional

**Query Parameters**:
- `page`: Page number (default: 1)
- `pageSize`: Items per page (default: 20)
- `search`: Search by name (optional)

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "speciesId": "770e8400-e29b-41d4-a716-446655440000",
        "name": "Monstera Deliciosa",
        "scientificName": "Monstera deliciosa",
        "description": "Large tropical plant with split leaves",
        "wateringFrequencyDays": 4,
        "lightRequirement": "bright_indirect",
        "optimalTemperature": 22,
        "optimalHumidity": 65,
        "createdAt": "2026-01-01T00:00:00Z"
      }
    ],
    "pagination": {
      "page": 1,
      "pageSize": 20,
      "totalItems": 150,
      "totalPages": 8
    }
  }
}
```

---

#### 7. Search Plant Species

**Endpoint**: `GET /api/species/search`

**Authentication**: Optional

**Query Parameters**:
- `q`: Search keyword (required)
- `limit`: Max results (default: 10)

**Example**: `/api/species/search?q=monstera&limit=5`

**Response** (200 OK):
```json
{
  "success": true,
  "data": [
    {
      "speciesId": "770e8400-e29b-41d4-a716-446655440000",
      "name": "Monstera Deliciosa",
      "scientificName": "Monstera deliciosa"
    },
    {
      "speciesId": "880e8400-e29b-41d4-a716-446655440000",
      "name": "Monstera Adansonii",
      "scientificName": "Monstera adansonii"
    }
  ]
}
```

---

### Care Log Endpoints

#### 8. Log Care Activity

**Endpoint**: `POST /api/care/log`

**Authentication**: Required

**Description**: Log a care activity for a plant

**Request Body**:
```json
{
  "plantId": "660f5400-e29b-41d4-a716-446655440000",
  "careType": "watering",
  "notes": "Watered thoroughly until water drains from bottom"
}
```

**Care Types**: `watering`, `fertilizing`, `pruning`, `repotting`, `cleaning`, `pest_treatment`

**Response** (201 Created):
```json
{
  "success": true,
  "message": "Care logged successfully",
  "data": {
    "careLogId": "990f5400-e29b-41d4-a716-446655440000",
    "plantId": "660f5400-e29b-41d4-a716-446655440000",
    "careType": "watering",
    "notes": "Watered thoroughly until water drains from bottom",
    "careDate": "2026-07-01T10:30:00Z",
    "nextCareDate": "2026-07-05T10:30:00Z"
  }
}
```

---

#### 9. Get Care Logs

**Endpoint**: `GET /api/care/{plantId}/logs`

**Authentication**: Required

**Query Parameters**:
- `days` (optional): Last N days (default: 90)
- `page` (optional): Page number (default: 1)

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "careLogId": "990f5400-e29b-41d4-a716-446655440000",
        "plantId": "660f5400-e29b-41d4-a716-446655440000",
        "careType": "watering",
        "notes": "Watered thoroughly",
        "careDate": "2026-07-01T10:30:00Z"
      }
    ],
    "totalCount": 15
  }
}
```

---

#### 10. Get Care Schedule

**Endpoint**: `GET /api/care/{plantId}/schedule`

**Authentication**: Required

**Description**: Get recommended care schedule for plant

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "plantId": "660f5400-e29b-41d4-a716-446655440000",
    "nextWateringDate": "2026-07-05T10:30:00Z",
    "nextFertilizingDate": "2026-07-22T10:30:00Z",
    "nextPruningDate": "2026-08-15T10:30:00Z",
    "wateringFrequencyDays": 4,
    "fertilizingFrequencyDays": 21,
    "pruningFrequencyDays": 45,
    "specialNotes": "Watch for spider mites in dry conditions",
    "aiRecommendations": "Plant appears healthy. Consider increasing humidity in summer."
  }
}
```

---

### Consultation Endpoints

#### 11. Create Consultation

**Endpoint**: `POST /api/consultations`

**Authentication**: Required

**Description**: Create consultation request with expert

**Request Body**:
```json
{
  "plantId": "660f5400-e29b-41d4-a716-446655440000",
  "title": "Yellow leaves on Monstera",
  "description": "My Monstera has been developing yellow leaves despite regular watering. The humidity is around 60%. Not sure what's wrong."
}
```

**Response** (201 Created):
```json
{
  "success": true,
  "message": "Consultation created successfully",
  "data": {
    "consultationId": "aa0e8400-e29b-41d4-a716-446655440000",
    "plantId": "660f5400-e29b-41d4-a716-446655440000",
    "title": "Yellow leaves on Monstera",
    "status": "assigned",
    "assignedExpert": {
      "expertId": "bb0e8400-e29b-41d4-a716-446655440000",
      "name": "Dr. Plant Expert",
      "specialization": "Tropical Plants",
      "averageRating": 4.8
    },
    "createdAt": "2026-07-01T10:30:00Z"
  }
}
```

---

#### 12. Get Consultation

**Endpoint**: `GET /api/consultations/{consultationId}`

**Authentication**: Required

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "consultationId": "aa0e8400-e29b-41d4-a716-446655440000",
    "plantId": "660f5400-e29b-41d4-a716-446655440000",
    "title": "Yellow leaves on Monstera",
    "description": "My Monstera has been developing yellow leaves...",
    "status": "in_progress",
    "createdBy": {
      "userId": "550e8400-e29b-41d4-a716-446655440000",
      "fullName": "John Doe"
    },
    "assignedExpert": {
      "expertId": "bb0e8400-e29b-41d4-a716-446655440000",
      "name": "Dr. Plant Expert",
      "specialization": "Tropical Plants"
    },
    "createdAt": "2026-07-01T10:30:00Z",
    "resolvedAt": null
  }
}
```

---

#### 13. Get My Consultations

**Endpoint**: `GET /api/consultations`

**Authentication**: Required

**Query Parameters**:
- `status` (optional): pending, assigned, in_progress, resolved
- `page` (optional): Page number

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "consultationId": "aa0e8400-e29b-41d4-a716-446655440000",
        "title": "Yellow leaves on Monstera",
        "status": "in_progress",
        "plant": {"plantId": "660f5400-e29b-41d4-a716-446655440000", "name": "My Monstera"},
        "expert": {"name": "Dr. Plant Expert", "averageRating": 4.8},
        "createdAt": "2026-07-01T10:30:00Z"
      }
    ],
    "pagination": {"page": 1, "totalItems": 5}
  }
}
```

---

#### 14. Send Chat Message

**Endpoint**: `POST /api/consultations/{consultationId}/chat`

**Authentication**: Required

**Description**: Send message in consultation chat

**Request Body**:
```json
{
  "message": "Thank you for the advice! Should I repot the plant?"
}
```

**Response** (201 Created):
```json
{
  "success": true,
  "data": {
    "messageId": "cc0e8400-e29b-41d4-a716-446655440000",
    "consultationId": "aa0e8400-e29b-41d4-a716-446655440000",
    "senderId": "550e8400-e29b-41d4-a716-446655440000",
    "senderName": "John Doe",
    "message": "Thank you for the advice! Should I repot the plant?",
    "sentAt": "2026-07-01T11:00:00Z"
  }
}
```

---

#### 15. Get Chat History

**Endpoint**: `GET /api/consultations/{consultationId}/chat`

**Authentication**: Required

**Query Parameters**:
- `limit` (optional): Max messages (default: 50)
- `offset` (optional): Pagination offset (default: 0)

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "consultationId": "aa0e8400-e29b-41d4-a716-446655440000",
    "messages": [
      {
        "messageId": "cc0e8400-e29b-41d4-a716-446655440000",
        "senderId": "550e8400-e29b-41d4-a716-446655440000",
        "senderName": "John Doe",
        "message": "Thank you for the advice!",
        "sentAt": "2026-07-01T11:00:00Z"
      }
    ]
  }
}
```

---

#### 16. Resolve Consultation

**Endpoint**: `POST /api/consultations/{consultationId}/resolve`

**Authentication**: Required (Expert only)

**Request Body**:
```json
{
  "summary": "Plant needs less water and better drainage. Humidity looks good."
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Consultation resolved",
  "data": {
    "consultationId": "aa0e8400-e29b-41d4-a716-446655440000",
    "status": "resolved",
    "resolvedAt": "2026-07-01T12:00:00Z"
  }
}
```

---

### Expert Endpoints

#### 17. Get All Experts

**Endpoint**: `GET /api/experts`

**Authentication**: Optional

**Query Parameters**:
- `specialization` (optional): Filter by specialization
- `minRating` (optional): Minimum average rating (1-5)
- `page` (optional): Page number

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "expertId": "bb0e8400-e29b-41d4-a716-446655440000",
        "userId": "dd0e8400-e29b-41d4-a716-446655440000",
        "name": "Dr. Plant Expert",
        "specialization": "Tropical Plants",
        "yearsOfExperience": 15,
        "certification": "Certified Botanist",
        "averageRating": 4.8,
        "reviewCount": 245
      }
    ],
    "pagination": {"page": 1, "totalItems": 32}
  }
}
```

---

#### 18. Get Expert Profile

**Endpoint**: `GET /api/experts/{expertId}`

**Authentication**: Optional

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "expertId": "bb0e8400-e29b-41d4-a716-446655440000",
    "name": "Dr. Plant Expert",
    "email": "expert@plantcare.com",
    "specialization": "Tropical Plants",
    "yearsOfExperience": 15,
    "certification": "Certified Botanist",
    "bio": "Experienced plant care specialist with focus on tropical plants",
    "averageRating": 4.8,
    "reviewCount": 245,
    "responseTime": "< 2 hours",
    "ratings": [
      {
        "ratingId": "ee0e8400-e29b-41d4-a716-446655440000",
        "rating": 5,
        "comment": "Expert advice, very helpful!",
        "ratedBy": "John Doe",
        "ratedAt": "2026-06-28T10:00:00Z"
      }
    ]
  }
}
```

---

#### 19. Rate Expert

**Endpoint**: `POST /api/experts/{expertId}/rate`

**Authentication**: Required

**Description**: Rate an expert after consultation

**Request Body**:
```json
{
  "rating": 5,
  "comment": "Excellent advice! The plant is now thriving."
}
```

**Validation**:
- `rating`: 1-5 integer
- `comment`: Max 500 characters
- User must have completed consultation with expert

**Response** (201 Created):
```json
{
  "success": true,
  "message": "Rating submitted successfully",
  "data": {
    "ratingId": "ee0e8400-e29b-41d4-a716-446655440000",
    "expertId": "bb0e8400-e29b-41d4-a716-446655440000",
    "rating": 5,
    "comment": "Excellent advice!",
    "newAverageRating": 4.82,
    "createdAt": "2026-07-01T12:00:00Z"
  }
}
```

---

### Notification Endpoints

#### 20. Get Notifications

**Endpoint**: `GET /api/notifications`

**Authentication**: Required

**Query Parameters**:
- `isRead` (optional): true, false, or all (default: all)
- `type` (optional): care_reminder, consultation, system
- `page` (optional): Page number (default: 1)

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "notificationId": "ff0e8400-e29b-41d4-a716-446655440000",
        "title": "Time to water your Monstera",
        "message": "Your Monstera is due for watering today",
        "type": "care_reminder",
        "isRead": false,
        "data": {
          "plantId": "660f5400-e29b-41d4-a716-446655440000",
          "plantName": "My Monstera"
        },
        "createdAt": "2026-07-01T08:00:00Z",
        "readAt": null
      }
    ],
    "unreadCount": 5,
    "pagination": {"page": 1, "totalItems": 23}
  }
}
```

---

#### 21. Mark Notification as Read

**Endpoint**: `POST /api/notifications/{notificationId}/read`

**Authentication**: Required

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Notification marked as read"
}
```

---

#### 22. Mark All Notifications as Read

**Endpoint**: `POST /api/notifications/read-all`

**Authentication**: Required

**Response** (200 OK):
```json
{
  "success": true,
  "message": "All notifications marked as read"
}
```

---

#### 23. Delete Notification

**Endpoint**: `DELETE /api/notifications/{notificationId}`

**Authentication**: Required

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Notification deleted"
}
```

---

## AI Service API

**Base URL**: `/api/ai-assistant` (via Gateway)

### AI Chat Endpoints

#### 1. Chat with AI

**Endpoint**: `POST /api/ai-assistant/chat`

**Authentication**: Required

**Description**: Send message to AI assistant for plant care advice

**Request Body**:
```json
{
  "message": "Why are the leaves turning yellow?"
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "message": "Yellow leaves can be caused by several factors: overwatering, poor drainage, nutrient deficiency, or low humidity. For Monstera, the most common cause is overwatering. Check if the soil is soggy and ensure the pot has drainage holes.",
    "timestamp": "2026-07-01T10:30:00Z"
  }
}
```

**Error Responses**:
- `401 Unauthorized` - Missing or invalid token
- `400 Bad Request` - Empty message

---

#### 2. Clear Chat History

**Endpoint**: `DELETE /api/ai-assistant/chat/clear`

**Authentication**: Required

**Description**: Clear all chat history for current user

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Chat history cleared successfully"
}
```

**Error Responses**:
- `401 Unauthorized` - Missing or invalid token

---

## Gateway Service

### Health Check

#### 1. Gateway Health

**Endpoint**: `GET /health`

**Authentication**: Not required

**Response** (200 OK):
```json
{
  "status": "healthy",
  "services": {
    "iam": "healthy",
    "core": "healthy",
    "ai": "healthy"
  },
  "timestamp": "2026-07-01T10:30:00Z"
}
```

---

#### 2. Service Status

**Endpoint**: `GET /services/status`

**Response** (200 OK):
```json
{
  "services": [
    {
      "name": "IAM Service",
      "url": "http://iam-service:5004",
      "status": "running",
      "responseTime": "45ms"
    },
    {
      "name": "Core Service",
      "url": "http://core-service:5005",
      "status": "running",
      "responseTime": "62ms"
    },
    {
      "name": "AI Service",
      "url": "http://ai-service:5006",
      "status": "running",
      "responseTime": "1250ms"
    }
  ]
}
```

---

## Common Response Formats

### Success Response

```json
{
  "success": true,
  "message": "Operation completed successfully",
  "data": {}
}
```

### Error Response

```json
{
  "success": false,
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "Validation failed",
    "details": [
      {
        "field": "email",
        "issue": "Invalid email format"
      }
    ]
  }
}
```

### Paginated Response

```json
{
  "success": true,
  "data": {
    "items": [],
    "pagination": {
      "page": 1,
      "pageSize": 10,
      "totalItems": 100,
      "totalPages": 10
    }
  }
}
```

---

## Error Codes

| Code | HTTP Status | Description | Example |
|------|-------------|-------------|---------|
| `VALIDATION_ERROR` | 400 | Input validation failed | Invalid email format |
| `UNAUTHORIZED` | 401 | Missing or invalid authentication | JWT token expired |
| `FORBIDDEN` | 403 | Insufficient permissions | Not plant owner |
| `NOT_FOUND` | 404 | Resource not found | Plant not found |
| `CONFLICT` | 409 | Resource conflict | Email already registered |
| `RATE_LIMITED` | 429 | Rate limit exceeded | Too many requests |
| `INTERNAL_ERROR` | 500 | Server error | Database connection failed |
| `SERVICE_UNAVAILABLE` | 503 | Service temporarily unavailable | AI service down |

### Error Response Example

```json
{
  "success": false,
  "error": {
    "code": "UNAUTHORIZED",
    "message": "Invalid or expired token",
    "statusCode": 401
  }
}
```

---

## Rate Limiting

### Rate Limit Headers

```
X-RateLimit-Limit: 100
X-RateLimit-Remaining: 87
X-RateLimit-Reset: 1625145000
```

### Rate Limit Policies

| Endpoint | Limit | Window |
|----------|-------|--------|
| `/api/auth/login` | 5 | 15 minutes |
| `/api/auth/register` | 3 | 1 hour |
| `/api/ai-assistant/chat` | 20 | 1 hour |
| `/api/plants` | 100 | 1 hour |
| Default | 100 | 1 hour |

### Rate Limit Error

```json
{
  "success": false,
  "error": {
    "code": "RATE_LIMITED",
    "message": "Rate limit exceeded. Please try again in 5 minutes",
    "retryAfter": 300
  }
}
```

---

## WebSocket APIs

### SignalR Connection

#### Connection URL

```
wss://api.plantcare.com/hubs/chat?access_token=<JWT_TOKEN>
wss://api.plantcare.com/hubs/notifications?access_token=<JWT_TOKEN>
```

### Chat Hub

**Hub Name**: `/hubs/chat`

#### Methods (Server → Client)

```javascript
// Receive new message
connection.on("ReceiveMessage", (message) => {
  console.log(message);
  // {
  //   messageId: "...",
  //   consultationId: "...",
  //   senderId: "...",
  //   senderName: "John Doe",
  //   message: "...",
  //   sentAt: "2026-07-01T10:30:00Z"
  // }
});

// Consultation resolved
connection.on("ConsultationResolved", (data) => {
  console.log(data);
  // { consultationId: "...", resolvedAt: "..." }
});

// User typing indicator
connection.on("UserTyping", (data) => {
  console.log(data);
  // { userId: "...", userName: "John", isTyping: true }
});
```

#### Methods (Client → Server)

```javascript
// Send message
connection.invoke("SendMessage", {
  consultationId: "aa0e8400-e29b-41d4-a716-446655440000",
  message: "Hello expert!"
}).catch(err => console.error(err.toString()));

// Join consultation
connection.invoke("JoinConsultation", {
  consultationId: "aa0e8400-e29b-41d4-a716-446655440000"
}).catch(err => console.error(err.toString()));

// Leave consultation
connection.invoke("LeaveConsultation", {
  consultationId: "aa0e8400-e29b-41d4-a716-446655440000"
}).catch(err => console.error(err.toString()));

// Typing indicator
connection.invoke("SetTyping", {
  consultationId: "aa0e8400-e29b-41d4-a716-446655440000",
  isTyping: true
}).catch(err => console.error(err.toString()));
```

---

### Notification Hub

**Hub Name**: `/hubs/notifications`

#### Methods (Server → Client)

```javascript
// Receive notification
connection.on("ReceiveNotification", (notification) => {
  console.log(notification);
  // {
  //   notificationId: "...",
  //   title: "...",
  //   message: "...",
  //   type: "care_reminder",
  //   data: {...}
  // }
});

// Notification marked as read
connection.on("NotificationRead", (notificationId) => {
  console.log(notificationId);
});
```

---

## Client Examples

### JavaScript/Axios Example

```javascript
const axios = require('axios');

const api = axios.create({
  baseURL: 'http://localhost:52020',
  headers: {
    'Content-Type': 'application/json'
  }
});

// Login
async function login(email, password) {
  try {
    const response = await api.post('/api/auth/login', {
      email,
      password
    });
    
    const { accessToken, refreshToken } = response.data.data;
    localStorage.setItem('accessToken', accessToken);
    localStorage.setItem('refreshToken', refreshToken);
    
    // Set default header
    api.defaults.headers.common['Authorization'] = `Bearer ${accessToken}`;
    
    return response.data;
  } catch (error) {
    console.error('Login failed:', error.response.data);
  }
}

// Get plants
async function getPlants() {
  try {
    const response = await api.get('/api/plants');
    return response.data;
  } catch (error) {
    console.error('Failed to get plants:', error.response.data);
  }
}

// Create plant
async function createPlant(name, speciesId, location) {
  try {
    const response = await api.post('/api/plants', {
      name,
      speciesId,
      location
    });
    return response.data;
  } catch (error) {
    console.error('Failed to create plant:', error.response.data);
  }
}
```

### C# HttpClient Example

```csharp
using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

class PlantCareClient
{
    private readonly HttpClient _httpClient;
    private string _accessToken;

    public PlantCareClient()
    {
        _httpClient = new HttpClient 
        { 
            BaseAddress = new Uri("http://localhost:52020") 
        };
    }

    public async Task<bool> LoginAsync(string email, string password)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password
        });

        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadAsAsync<dynamic>();
            _accessToken = result.data.accessToken;
            _httpClient.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _accessToken);
            return true;
        }
        return false;
    }

    public async Task<dynamic> GetPlantsAsync()
    {
        var response = await _httpClient.GetAsync("/api/plants");
        return await response.Content.ReadAsAsync<dynamic>();
    }
}
```

### Python Requests Example

```python
import requests
import json

class PlantCareClient:
    def __init__(self, base_url="http://localhost:52020"):
        self.base_url = base_url
        self.session = requests.Session()
        self.access_token = None

    def login(self, email, password):
        response = self.session.post(
            f"{self.base_url}/api/auth/login",
            json={"email": email, "password": password}
        )
        if response.status_code == 200:
            data = response.json()
            self.access_token = data['data']['accessToken']
            self.session.headers.update({
                'Authorization': f'Bearer {self.access_token}'
            })
            return True
        return False

    def get_plants(self):
        response = self.session.get(f"{self.base_url}/api/plants")
        return response.json()

    def create_plant(self, name, species_id, location):
        response = self.session.post(
            f"{self.base_url}/api/plants",
            json={
                "name": name,
                "speciesId": species_id,
                "location": location
            }
        )
        return response.json()

# Usage
client = PlantCareClient()
if client.login("user@example.com", "password123"):
    plants = client.get_plants()
    print(plants)
```

---

## API Versioning

Current API version: **v1**

Future versions will maintain backward compatibility with `/api/v1/` prefix.

---

## Support

For API support and issues:
- **GitHub Issues**: https://github.com/plantcare/api/issues
- **Documentation**: https://docs.plantcare.com
- **Email**: support@plantcare.com
- **Discord**: https://discord.gg/plantcare

---

**Last Updated**: 2026-07-01  
**Status**: Production Ready  
**Version**: 1.0
