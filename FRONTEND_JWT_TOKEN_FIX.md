# Frontend'den UpdateUserClaims Çağrısı İçin JWT Token Gönderme

## Sorun
Admin kullanıcı UpdateUserClaims endpoint'ini çağrıyor olsa bile "Yetkiniz yok" hatası alıyor.

**Nedeni:** JWT token Authorization header'da gönderilmiyor.

---

## Çözüm: JWT Token'ı Authorization Header'da Gönder

### Angular Örneği

```typescript
import { HttpClient, HttpHeaders } from '@angular/common/http';

export class UserService {
  constructor(private http: HttpClient) {}

  updateUserClaims(userId: number, operationClaimIds: number[]) {
	const token = localStorage.getItem('token'); // Login sonrası kaydedilen token

	const headers = new HttpHeaders({
	  'Content-Type': 'application/json',
	  'Authorization': `Bearer ${token}` // ← ÇOK ÖNEMLİ
	});

	const body = {
	  userId: userId,
	  operationClaimIds: operationClaimIds
	};

	return this.http.post(
	  'http://localhost:5000/api/users/updateuserclaims',
	  body,
	  { headers: headers }
	);
  }
}
```

### React Örneği (Fetch API)

```javascript
async function updateUserClaims(userId, operationClaimIds) {
  const token = localStorage.getItem('token'); // Login sonrası kaydedilen token

  const response = await fetch(
	'http://localhost:5000/api/users/updateuserclaims',
	{
	  method: 'POST',
	  headers: {
		'Content-Type': 'application/json',
		'Authorization': `Bearer ${token}` // ← ÇOK ÖNEMLİ
	  },
	  body: JSON.stringify({
		userId: userId,
		operationClaimIds: operationClaimIds
	  })
	}
  );

  return await response.json();
}
```

### Axios Örneği

```javascript
import axios from 'axios';

export function updateUserClaims(userId, operationClaimIds) {
  const token = localStorage.getItem('token'); // Login sonrası kaydedilen token

  const config = {
	headers: {
	  'Content-Type': 'application/json',
	  'Authorization': `Bearer ${token}` // ← ÇOK ÖNEMLİ
	}
  };

  return axios.post(
	'http://localhost:5000/api/users/updateuserclaims',
	{
	  userId: userId,
	  operationClaimIds: operationClaimIds
	},
	config
  );
}
```

---

## HTTP İsteğini Kontrol Etme

### Browser Developer Tools ile Kontrol:

1. **F12** tuşuna bas (Developer Tools)
2. **Network** sekmesine git
3. `updateuserclaims` isteğine tıkla
4. **Headers** sekmesinde bak:

✅ **Doğru olmalı:**
```
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json
```

❌ **Yanlış (Sorun):**
```
Content-Type: application/json
(Authorization header YOKSUN!)
```

---

## Backend Hatası Debuglaması

Eğer token gönderiliyor olsa da hataya alıyorsan, backend'de sorun var demektir:

### Server'da Debug Etme:

`SecuredOperation.cs` dosyasında Print Statement Ekle:

```csharp
protected override void OnBefore(IInvocation invocation)
{
	// Debug: Token ve Claims'i Yazdır
	var user = _httpContextAccessor.HttpContext?.User;
	System.Diagnostics.Debug.WriteLine("=== DEBUG: SecuredOperation ===");
	System.Diagnostics.Debug.WriteLine($"User Identity: {user?.Identity?.Name}");
	System.Diagnostics.Debug.WriteLine($"User Claims: {string.Join(", ", user?.Claims?.Select(c => $"{c.Type}={c.Value}") ?? new string[0])}");
	System.Diagnostics.Debug.WriteLine($"Required Roles: {string.Join(", ", _roles)}");

	var roleClaims = _httpContextAccessor.HttpContext?.User?.ClaimRoles();
	System.Diagnostics.Debug.WriteLine($"Role Claims Found: {string.Join(", ", roleClaims ?? new List<string>())}");
	System.Diagnostics.Debug.WriteLine("================================");

	if (roleClaims != null)
	{
		foreach (var role in _roles)
		{
			if (roleClaims.Any(r => string.Equals(r, role.Trim(), StringComparison.OrdinalIgnoreCase)))
			{
				return;
			}
		}
	}
	throw new Exception(Messages.AuthorizationDenied);
}
```

Ardından Visual Studio Output Window'da çıktıyı kolayca görebilirsin.

---

## Token Login Sonrası Kaydedilmelidir

Frontend'in login fonksiyonu şu şekilde olmalı:

```typescript
// Login isteği
login(email: string, password: string) {
  return this.http.post('http://localhost:5000/api/auth/login', {
	email: email,
	password: password
  }).pipe(
	tap((response: any) => {
	  if (response.success && response.data?.token) {
		// Token'ı (localStorage) kaydet
		localStorage.setItem('token', response.data.token);
		console.log('Login successful, token saved');
	  }
	})
  );
}
```

---

## Özet Checklist

- ✅ Token login sonrası localStorage'a kaydediliyor mu?
- ✅ Authorization header'da "Bearer " prefix'i var mı?
- ✅ Token değeri boş/undefined değil mi?
- ✅ Frontend'deki API URL, backend URL'si ile eşleşiyor mu?
- ✅ CORS yapılandırması doğru mu? (Startup.cs'de: `app.UseCors(...)`)
- ✅ Backend Authorize attribute'u var mı? (Yoksa[Authorize] ekle veya [AllowAnonymous] kaldır)

---

## Hala Sorun Varsa

Şu dosyaları İncele:
1. `Startup.cs` - CORS ve Authentication konfigürasyonu
2. `SecuredOperation.cs` - Authorization interceptor
3. Frontend network tab - Token gönderiliyor mu?
4. Visual Studio Output - Debug Console çıktısı
