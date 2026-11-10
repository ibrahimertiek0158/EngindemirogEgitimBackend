# FRONTEND - REFRESH TOKEN KODU

## 1️⃣ LOGIN SONRASI TOKEN KAYDET

```javascript
// login.service.ts (Angular) veya auth.js (React)

async function login(email, password) {
  const response = await fetch('http://localhost:5000/api/auth/login', {
	method: 'POST',
	headers: {
	  'Content-Type': 'application/json'
	},
	body: JSON.stringify({
	  email: email,
	  password: password
	})
  });

  const data = await response.json();

  if (data.success) {
	// HER İKİ TOKEN'I KAYDET
	localStorage.setItem('accessToken', data.data.accessToken.token);
	localStorage.setItem('refreshToken', data.data.refreshToken.token);
	localStorage.setItem('accessTokenExpiration', data.data.accessToken.expiration);

	console.log('Login başarılı!');
	return true;
  } else {
	console.error('Login hatası:', data.message);
	return false;
  }
}
```

---

## 2️⃣ TOKEN OTOMATIK YENILEME

```javascript
// API interceptor veya service

async function refreshAccessToken() {
  const refreshToken = localStorage.getItem('refreshToken');

  if (!refreshToken) {
	console.log('Refresh token yok, logout et');
	logout();
	return false;
  }

  const response = await fetch('http://localhost:5000/api/auth/refreshtoken', {
	method: 'POST',
	headers: {
	  'Content-Type': 'application/json'
	},
	body: JSON.stringify({
	  refreshToken: refreshToken
	})
  });

  const data = await response.json();

  if (data.success) {
	// YENİ TOKEN'LARI KAYDET
	localStorage.setItem('accessToken', data.data.accessToken.token);
	localStorage.setItem('refreshToken', data.data.refreshToken.token);
	localStorage.setItem('accessTokenExpiration', data.data.accessToken.expiration);

	console.log('Token yenilendi');
	return true;
  } else {
	console.error('Token refresh hatası:', data.message);
	logout();
	return false;
  }
}

// HER API ÇAĞRISINDAN ÖNCE KONTROL ET
async function checkTokenAndRefresh() {
  const expirationStr = localStorage.getItem('accessTokenExpiration');

  if (!expirationStr) {
	logout();
	return false;
  }

  const expirationDate = new Date(expirationStr);
  const now = new Date();

  // Token 5 dakika kalmışsa yenile
  const fiveMinutes = 5 * 60 * 1000;

  if (now.getTime() > expirationDate.getTime() - fiveMinutes) {
	console.log('Token yakında bitecek, yenile...');
	return await refreshAccessToken();
  }

  return true;
}

// API CALL WRAPPER
async function apiCall(endpoint, method = 'GET', body = null) {
  // 1. Token kontrol et
  const isTokenValid = await checkTokenAndRefresh();
  if (!isTokenValid) {
	return null;
  }

  // 2. API çağrısı yap
  const token = localStorage.getItem('accessToken');
  const options = {
	method: method,
	headers: {
	  'Content-Type': 'application/json',
	  'Authorization': `Bearer ${token}`
	}
  };

  if (body) {
	options.body = JSON.stringify(body);
  }

  const response = await fetch(`http://localhost:5000${endpoint}`, options);
  return await response.json();
}
```

---

## 3️⃣ LOGOUT

```javascript
function logout() {
  const refreshToken = localStorage.getItem('refreshToken');

  // Backend'e haber ver (opsiyonel)
  if (refreshToken) {
	fetch('http://localhost:5000/api/auth/logout', {
	  method: 'POST',
	  headers: {
		'Content-Type': 'application/json',
		'Authorization': `Bearer ${localStorage.getItem('accessToken')}`
	  },
	  body: JSON.stringify({ refreshToken: refreshToken })
	});
  }

  // localStorage'ı temizle
  localStorage.clear();

  // Login page'e yönlendir
  window.location.href = '/login';
}
```

---

## 4️⃣ KULLANIM ÖRNEĞİ

```javascript
// UpdateUserClaims isteği - DOĞRU YOL
const updateUserClaims = async (userId, roleIds) => {
  return await apiCall('/api/users/updateuserclaims', 'POST', {
	userId: userId,
	operationClaimIds: roleIds
  });
};

// Kullanım
const result = await updateUserClaims(100, [2, 3]);
if (result.success) {
  console.log('Başarılı!');
} else {
  console.error('Hata:', result.message);
}
```

---

## 5️⃣ ANGULAR INTERCEPTOR (OPSİYONEL)

```typescript
import { Injectable } from '@angular/core';
import { HttpInterceptor, HttpRequest, HttpHandler, HttpEvent } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable()
export class AuthInterceptor implements HttpInterceptor {

  intercept(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
	const token = localStorage.getItem('accessToken');

	if (token) {
	  req = req.clone({
		setHeaders: {
		  Authorization: `Bearer ${token}`
		}
	  });
	}

	return next.handle(req);
  }
}

// app.module.ts'de kayıt et:
// providers: [{ provide: HTTP_INTERCEPTORS, useClass: AuthInterceptor, multi: true }]
```

---

## 🚀 TEST ETME - POSTMAN

### 1. Login:
```
POST http://localhost:5000/api/auth/login
Body:
{
  "email": "user@example.com",
  "password": "password123"
}

Response:
{
  "success": true,
  "data": {
	"accessToken": {
	  "token": "eyJhbGc...",
	  "expiration": "2024-01-20T12:30:00"
	},
	"refreshToken": {
	  "token": "base64string...",
	  "expiryDate": "2024-01-27T12:00:00"
	}
  }
}
```

### 2. Refresh Token:
```
POST http://localhost:5000/api/auth/refreshtoken
Body:
{
  "refreshToken": "base64string..."
}

Response:
{
  "success": true,
  "data": {
	"accessToken": {
	  "token": "eyJhbGc...(yeni)",
	  "expiration": "2024-01-20T12:40:00"
	},
	"refreshToken": {
	  "token": "base64string...(yeni)",
	  "expiryDate": "2024-01-27T12:30:00"
	}
  }
}
```

### 3. Logout:
```
POST http://localhost:5000/api/auth/logout
Authorization: Bearer eyJhbGc...
Body:
{
  "refreshToken": "base64string..."
}

Response:
{
  "success": true,
  "message": "Başarıyla çıkış yaptınız"
}
```

---

✅ TÜMLÜ! Backend'i sen yazarken, Frontend'i sen yaz! 🚀
