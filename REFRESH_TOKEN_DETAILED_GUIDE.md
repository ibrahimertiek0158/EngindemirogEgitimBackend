# Access Token'dan Refresh Token'a Geçiş - Detaylı Açıklama

## 1️⃣ KAVRAMLAR

### Access Token (Mevcut Sistem)
- **Ömrü:** Kısa (10 dakika gibi)
- **Kullanım:** API isteklerinde Authorization header'da gönderilir
- **Problem:** Süresi bittikten sonra yeniden login gerekir

### Refresh Token (Eklenecek)
- **Ömrü:** Uzun (7 gün, 30 gün gibi)
- **Kullanım:** Yeni access token almak için kullanılır
- **Avantaj:** Kullanıcı yeniden login etmek zorunda kalmaz

### Akış (Diagram)
```
1. Login
   ↓
   Backend: Access Token (10 dakika) + Refresh Token (7 gün) üret
   ↓
2. Frontend: Her ikisini localStorage'a kaydet
   ↓
3. API çağrısı yap (Access Token ile)
   ↓
4. Access Token süresi bitti mi?
   ├─ HAYIR → Normal devam
   └─ EVET → Refresh Token ile yeni Access Token iste
	 └─ Backend: Refresh Token'ı kontrol et, yeni Access Token ver
	 └─ Frontend: Yeni Access Token'ı localStorage'a kaydet
	 └─ Başarısız olursa → Yeniden login gerekir
```

---

## 2️⃣ VERITABANINA REFRESH TOKEN TABLOSU EKLE

### SQL Script

```sql
-- RefreshTokens tablosu oluştur
CREATE TABLE RefreshTokens (
	Id INT PRIMARY KEY IDENTITY(1,1),
	UserId INT NOT NULL,
	Token NVARCHAR(MAX) NOT NULL,
	ExpiryDate DATETIME NOT NULL,
	IsRevoked BIT DEFAULT 0,
	CreatedDate DATETIME DEFAULT GETDATE(),
	FOREIGN KEY (UserId) REFERENCES Users(Id)
		ON DELETE CASCADE
);

-- Index ekle (performans için)
CREATE INDEX IX_RefreshTokens_UserId ON RefreshTokens(UserId);
CREATE INDEX IX_RefreshTokens_Token ON RefreshTokens(Token);
```

### Açıklama
- **Id:** Benzersiz tanımlayıcı
- **UserId:** Hangi kullanıcıya ait
- **Token:** Refresh token string'i
- **ExpiryDate:** Token ne zaman süresi bitecek
- **IsRevoked:** Logout yapılırsa 1 olur (token geçersiz hale gelir)
- **CreatedDate:** Ne zaman oluşturuldu

---

## 3️⃣ C# MODEL SINIFI OLUŞTUR

**Yol:** `Core/Entities/Concrete/RefreshToken.cs`

```csharp
using Core.Entities;
using System;

namespace Core.Entities.Concrete
{
	public class RefreshToken : IEntity
	{
		public int Id { get; set; }
		public int UserId { get; set; }
		public string Token { get; set; }
		public DateTime ExpiryDate { get; set; }
		public bool IsRevoked { get; set; }
		public DateTime CreatedDate { get; set; }
	}
}
```

---

## 4️⃣ ACCESS TOKEN SÜRESI AYARLA

**Mevcut dosya:** `Core/Utilities/Security/JWT/AccessToken.cs`

```csharp
using System;

namespace Core.Utilities.Security.JWT
{
	public class AccessToken
	{
		public string Token { get; set; }
		public DateTime Expiration { get; set; }
	}
}
```

**Bunu şu şekilde genişlet:**

```csharp
using System;

namespace Core.Utilities.Security.JWT
{
	public class AccessToken
	{
		public string Token { get; set; }
		public DateTime Expiration { get; set; }
	}

	public class TokenResponse
	{
		public AccessToken AccessToken { get; set; }
		public RefreshToken RefreshToken { get; set; }
	}

	public class RefreshToken
	{
		public string Token { get; set; }
		public DateTime ExpiryDate { get; set; }
	}
}
```

---

## 5️⃣ TOKENCONFIGURATION - REFRESH TOKEN SÜRESI

**Dosya:** `Core/Utilities/Security/JWT/TokenOptions.cs`

```csharp
namespace Core.Utilities.Security.JWT
{
	public class TokenOptions
	{
		public string Audience { get; set; }
		public string Issuer { get; set; }
		public int AccessTokenExpiration { get; set; }
		public string SecurityKey { get; set; }
		public int RefreshTokenExpiration { get; set; }  // ← EKLE
	}
}
```

**appsettings.json dosyasında:**

```json
{
  "TokenOptions": {
	"Audience": "http://localhost:4200",
	"Issuer": "http://localhost:5000",
	"AccessTokenExpiration": 10,
	"RefreshTokenExpiration": 10080,
	"SecurityKey": "super secret key more than 16 bytes for HmacSha256"
  }
}
```

**Açıklama:**
- AccessTokenExpiration: 10 dakika
- RefreshTokenExpiration: 10080 dakika = 7 gün

---

## 6️⃣ JWTHELPER - REFRESH TOKEN ÜRETME

**Dosya:** `Core/Utilities/Security/JWT/JwtHelper.cs`

Mevcut koduna şu method'u ekle:

```csharp
// Mevcut CreateToken() method'unun ENDİNE şunu ekle

public RefreshToken CreateRefreshToken()
{
	var randomNumber = new byte[64];
	using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
	{
		rng.GetBytes(randomNumber);
	}

	var refreshToken = new RefreshToken
	{
		Token = System.Convert.ToBase64String(randomNumber),
		ExpiryDate = DateTime.UtcNow.AddMinutes(_tokenOptions.RefreshTokenExpiration)
	};

	return refreshToken;
}

// Bu method'u ekle (refresh token'dan yeni access token oluştur)
public AccessToken CreateAccessTokenFromRefreshToken(User user, List<OperationClaim> operationClaims)
{
	_accessTokenExpiration = DateTime.Now.AddMinutes(_tokenOptions.AccessTokenExpiration);
	var securityKey = SecurityKeyHelper.CreateSecurityKey(_tokenOptions.SecurityKey);
	var signingCredentials = SigningCredentialsHelper.CreateSigningCredentials(securityKey);
	var jwt = CreateJwtSecurityToken(_tokenOptions, user, signingCredentials, operationClaims);
	var jwtSecurityTokenHandler = new JwtSecurityTokenHandler();
	var token = jwtSecurityTokenHandler.WriteToken(jwt);

	return new AccessToken
	{
		Token = token,
		Expiration = _accessTokenExpiration
	};
}
```

---

## 7️⃣ IREFRESHTOKEN INTERFACE - DATA ACCESS

**Yol:** `DataAccess/Abstract/IRefreshTokenDal.cs`

```csharp
using Core.DataAccess;
using Core.Entities.Concrete;

namespace DataAccess.Abstract
{
	public interface IRefreshTokenDal : IEntityRepository<RefreshToken>
	{
		RefreshToken GetByToken(string token);
		void RevokeToken(int tokenId);
		void RevokeAllUserTokens(int userId);
	}
}
```

---

## 8️⃣ EFREFRESHTOKEN DAL - VERİTABANI OPERASYONLARI

**Yol:** `DataAccess/Concrete/EntityFramework/EfRefreshTokenDal.cs`

```csharp
using Core.DataAccess.EntityFramework;
using Core.Entities.Concrete;
using DataAccess.Abstract;
using System.Linq;

namespace DataAccess.Concrete.EntityFramework
{
	public class EfRefreshTokenDal : EfEntityRepositoryBase<RefreshToken, NorthwindContext>, IRefreshTokenDal
	{
		public RefreshToken GetByToken(string token)
		{
			using (var context = new NorthwindContext())
			{
				return context.RefreshTokens.FirstOrDefault(r => r.Token == token && !r.IsRevoked);
			}
		}

		public void RevokeToken(int tokenId)
		{
			using (var context = new NorthwindContext())
			{
				var token = context.RefreshTokens.Find(tokenId);
				if (token != null)
				{
					token.IsRevoked = true;
					context.SaveChanges();
				}
			}
		}

		public void RevokeAllUserTokens(int userId)
		{
			using (var context = new NorthwindContext())
			{
				var userTokens = context.RefreshTokens
					.Where(r => r.UserId == userId && !r.IsRevoked)
					.ToList();

				foreach (var token in userTokens)
				{
					token.IsRevoked = true;
				}
				context.SaveChanges();
			}
		}
	}
}
```

---

## 9️⃣ IREFRESHTOKEN SERVICE - BIZ LOGIC

**Yol:** `Business/Abstract/IRefreshTokenService.cs`

```csharp
using Core.Entities.Concrete;
using Core.Utilities.Results;

namespace Business.Abstract
{
	public interface IRefreshTokenService
	{
		IResult Add(RefreshToken refreshToken);
		IResult ValidateRefreshToken(string token);
		IResult RevokeToken(string token);
	}
}
```

---

## 🔟 REFRESHTOKEN MANAGER - SERVICE IMPLEMENT

**Yol:** `Business/Concrete/RefreshTokenManager.cs`

```csharp
using Business.Abstract;
using Core.Entities.Concrete;
using Core.Utilities.Results;
using DataAccess.Abstract;
using System;

namespace Business.Concrete
{
	public class RefreshTokenManager : IRefreshTokenService
	{
		private IRefreshTokenDal _refreshTokenDal;

		public RefreshTokenManager(IRefreshTokenDal refreshTokenDal)
		{
			_refreshTokenDal = refreshTokenDal;
		}

		public IResult Add(RefreshToken refreshToken)
		{
			_refreshTokenDal.Add(refreshToken);
			return new SuccessResult("Refresh token kaydedildi.");
		}

		public IResult ValidateRefreshToken(string token)
		{
			var refreshToken = _refreshTokenDal.GetByToken(token);

			if (refreshToken == null)
			{
				return new ErrorResult("Refresh token bulunamadı.");
			}

			if (refreshToken.IsRevoked)
			{
				return new ErrorResult("Refresh token iptal edilmiş.");
			}

			if (refreshToken.ExpiryDate < DateTime.UtcNow)
			{
				return new ErrorResult("Refresh token süresi dolmuş.");
			}

			return new SuccessResult("Refresh token geçerli.");
		}

		public IResult RevokeToken(string token)
		{
			var refreshToken = _refreshTokenDal.GetByToken(token);
			if (refreshToken == null)
			{
				return new ErrorResult("Refresh token bulunamadı.");
			}

			_refreshTokenDal.RevokeToken(refreshToken.Id);
			return new SuccessResult("Refresh token iptal edildi.");
		}
	}
}
```

---

## 1️⃣1️⃣ AUTHMANAGER - LOGIN VE REFRESH ENDPOINT

**Dosya:** `Business/Concrete/AuthManager.cs` (GENIŞLET)

Mevcut `CreateAccessToken()` method'unun yanına şu method'ları ekle:

```csharp
// STEP 1: Login sırasında hem Access hem Refresh token üret
public IDataResult<TokenResponse> CreateTokenResponse(User user)
{
	var operationClaims = _userService.GetClaims(user);
	var accessToken = _tokenHelper.CreateToken(user, operationClaims);
	var refreshToken = _tokenHelper.CreateRefreshToken();

	return new SuccessDataResult<TokenResponse>(
		new TokenResponse
		{
			AccessToken = accessToken,
			RefreshToken = refreshToken
		},
		$"Hoşgeldiniz {user.FirstName} {user.LastName}"
	);
}

// STEP 2: Refresh token ile yeni access token oluştur
public IDataResult<AccessToken> RefreshAccessToken(string refreshTokenString)
{
	// Daha sonra AuthController'da çağrılacak
	// Burada user bilgisine ihtiyacımız var (aşağıda göster)

	// Şimdilik interface'te tanımlayabiliriz
	return null;
}
```

---

## 1️⃣2️⃣ DATABASE CONTEXT - REFRESHTOKEN EKLE

**Dosya:** `DataAccess/Concrete/EntityFramework/NorthwindContext.cs`

```csharp
using Core.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Concrete.EntityFramework
{
	public class NorthwindContext : DbContext
	{
		protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
		{
			optionsBuilder.UseSqlServer(
				@"Server=(localdb)\mssqllocaldb;Database=Northwind;Trusted_Connection=true");
		}

		public DbSet<User> Users { get; set; }
		public DbSet<OperationClaim> OperationClaims { get; set; }
		public DbSet<UserOperationClaim> UserOperationClaims { get; set; }
		public DbSet<RefreshToken> RefreshTokens { get; set; }  // ← EKLE
	}
}
```

---

## 1️⃣3️⃣ API CONTROLLER - REFRESH ENDPOINT

**Dosya:** `WebAPI/Controllers/AuthController.cs` (Yeni endpoint ekle)

```csharp
[HttpPost("refreshtoken")]
public IActionResult RefreshToken([FromBody] RefreshTokenRequest request)
{
	// 1. Refresh Token'ı validate et
	var validationResult = _refreshTokenService.ValidateRefreshToken(request.RefreshToken);
	if (!validationResult.Success)
	{
		return BadRequest(validationResult);
	}

	// 2. Refresh Token'dan User ID'yi al
	var refreshTokenEntity = _refreshTokenDal.GetByToken(request.RefreshToken);
	var user = _userService.GetById(refreshTokenEntity.UserId).Data;

	if (user == null)
	{
		return BadRequest(new ErrorResult("Kullanıcı bulunamadı."));
	}

	// 3. Yeni Access Token oluştur
	var operationClaims = _userService.GetClaims(user);
	var newAccessToken = _tokenHelper.CreateToken(user, operationClaims);

	// 4. Eski Refresh Token'ı iptal et ve yeni Refresh Token oluştur
	_refreshTokenService.RevokeToken(request.RefreshToken);
	var newRefreshToken = _tokenHelper.CreateRefreshToken();

	// 5. Yeni Refresh Token'ı veritabanına kaydet
	_refreshTokenService.Add(new RefreshToken
	{
		UserId = user.Id,
		Token = newRefreshToken.Token,
		ExpiryDate = newRefreshToken.ExpiryDate
	});

	// 6. Response'u gönder
	return Ok(new SuccessDataResult<TokenResponse>(
		new TokenResponse
		{
			AccessToken = newAccessToken,
			RefreshToken = newRefreshToken
		},
		"Token yenilendi."
	));
}
```

### Request Model:

```csharp
public class RefreshTokenRequest
{
	public string RefreshToken { get; set; }
}
```

---

## 1️⃣4️⃣ LOGIN ENDPOINT - REFRESH TOKEN KAYDET

**Mevcut:** `Business/Concrete/AuthManager.cs` → `Login()` method'u

Login başarılı olunduktan sonra şunu ekle:

```csharp
public IDataResult<User> Login(UserForLoginDto userForLoginDto)
{
	var userToCheck = _userService.GetByMail(userForLoginDto.Email);
	if (userToCheck == null)
	{
		return new ErrorDataResult<User>("Kullanıcı bulunamadı");
	}

	if (!HashingHelper.VerifyPasswordHash(userForLoginDto.Password, userToCheck.PasswordHash, userToCheck.PasswordSalt))
	{
		return new ErrorDataResult<User>("Parola hatası");
	}

	return new SuccessDataResult<User>(userToCheck, "Başarılı giriş");
}

// YENI METHOD - Login Controller'dan çağrılacak
public IDataResult<TokenResponse> LoginAndCreateTokens(UserForLoginDto userForLoginDto)
{
	var userToCheck = _userService.GetByMail(userForLoginDto.Email);
	if (userToCheck == null)
	{
		return new ErrorDataResult<TokenResponse>(null, "Kullanıcı bulunamadı");
	}

	if (!HashingHelper.VerifyPasswordHash(userForLoginDto.Password, userToCheck.PasswordHash, userToCheck.PasswordSalt))
	{
		return new ErrorDataResult<TokenResponse>(null, "Parola hatası");
	}

	// Access + Refresh Token oluştur
	var operationClaims = _userService.GetClaims(userToCheck);
	var accessToken = _tokenHelper.CreateToken(userToCheck, operationClaims);
	var refreshToken = _tokenHelper.CreateRefreshToken();

	// Refresh Token'ı veritabanına kaydet
	var refreshTokenEntity = new RefreshToken
	{
		UserId = userToCheck.Id,
		Token = refreshToken.Token,
		ExpiryDate = refreshToken.ExpiryDate
	};
	_refreshTokenDal.Add(refreshTokenEntity);

	return new SuccessDataResult<TokenResponse>(
		new TokenResponse
		{
			AccessToken = accessToken,
			RefreshToken = refreshToken
		},
		$"Hoşgeldiniz {userToCheck.FirstName} {userToCheck.LastName}"
	);
}
```

---

## 1️⃣5️⃣ DEPENDENCY INJECTION - STARTUP

**Dosya:** `WebAPI/Startup.cs` veya `Core/DependencyResolvers/CoreModule.cs`

Şu kayıtları ekle:

```csharp
// Autofac Module'ünde:
builder.RegisterType<RefreshTokenManager>().As<IRefreshTokenService>();
builder.RegisterType<EfRefreshTokenDal>().As<IRefreshTokenDal>();

// veya Startup.cs'de:
services.AddScoped<IRefreshTokenService, RefreshTokenManager>();
services.AddScoped<IRefreshTokenDal, EfRefreshTokenDal>();
```

---

## 1️⃣6️⃣ FRONTEND - TOKEN YÖNETIMI

### localStorage'a Kaydetme

```javascript
// Login başarılı olduğunda:
const response = await fetch('/api/auth/login', {...});
const data = await response.json();

if (data.success) {
  // Her iki token'ı kaydet
  localStorage.setItem('accessToken', data.data.accessToken.token);
  localStorage.setItem('refreshToken', data.data.refreshToken.token);
  localStorage.setItem('tokenExpiration', data.data.accessToken.expiration);
}
```

### Access Token Süresi Bitince Otomatik Yenile

```javascript
// API çağrısından önce checkAndRefreshToken() çağır

async function checkAndRefreshToken() {
  const expiration = localStorage.getItem('tokenExpiration');
  const now = new Date();
  const expirationDate = new Date(expiration);

  // Token 1 dakika kalmışsa yenile
  if (now > new Date(expirationDate.getTime() - 60000)) {
	const refreshToken = localStorage.getItem('refreshToken');

	try {
	  const response = await fetch('/api/auth/refreshtoken', {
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
		// Yeni token'ları kaydet
		localStorage.setItem('accessToken', data.data.accessToken.token);
		localStorage.setItem('refreshToken', data.data.refreshToken.token);
		localStorage.setItem('tokenExpiration', data.data.accessToken.expiration);
	  } else {
		// Refresh başarısız → Yeniden login gerekir
		localStorage.clear();
		window.location.href = '/login';
	  }
	} catch (error) {
	  console.error('Token refresh hatası:', error);
	  localStorage.clear();
	  window.location.href = '/login';
	}
  }
}

// Her API çağrısından önce:
async function apiCall(endpoint, options = {}) {
  await checkAndRefreshToken(); // ← ÖNEMLİ

  const token = localStorage.getItem('accessToken');
  const response = await fetch(endpoint, {
	...options,
	headers: {
	  ...options.headers,
	  'Authorization': `Bearer ${token}`
	}
  });

  return response.json();
}
```

---

## 1️⃣7️⃣ LOGOUT - TOKEN İPTAL

```csharp
[HttpPost("logout")]
[Authorize]
public IActionResult Logout([FromBody] LogoutRequest request)
{
	var result = _refreshTokenService.RevokeToken(request.RefreshToken);

	if (!result.Success)
	{
		return BadRequest(result);
	}

	return Ok(new SuccessResult("Başarıyla çıkış yaptınız."));
}

public class LogoutRequest
{
	public string RefreshToken { get; set; }
}
```

Frontend:
```javascript
function logout() {
  const refreshToken = localStorage.getItem('refreshToken');

  fetch('/api/auth/logout', {
	method: 'POST',
	headers: {
	  'Content-Type': 'application/json',
	  'Authorization': `Bearer ${localStorage.getItem('accessToken')}`
	},
	body: JSON.stringify({ refreshToken: refreshToken })
  });

  localStorage.clear();
  window.location.href = '/login';
}
```

---

## 📊 ÖZET - NEYİ NERDE YAPACAKSIN

1. ✅ **Database:** RefreshTokens tablosu oluştur
2. ✅ **Model:** RefreshToken, TokenResponse sınıfları
3. ✅ **Config:** TokenOptions'a RefreshTokenExpiration ekle
4. ✅ **JWT Helper:** CreateRefreshToken() ve CreateAccessTokenFromRefreshToken() method'ları
5. ✅ **Data Access:** IRefreshTokenDal ve EfRefreshTokenDal
6. ✅ **Service:** IRefreshTokenService ve RefreshTokenManager
7. ✅ **Auth Manager:** LoginAndCreateTokens() method'u
8. ✅ **Controller:** /refreshtoken ve /logout endpoint'leri
9. ✅ **Dependency:** Startup'ta kayıt yap
10. ✅ **Frontend:** Token yönetimi, otomatik yenileme, localStorage

---

## ⚠️ ÖNEMLİ NOTLAR

- **Refresh Token'ı HTTP-Only Cookie'de sakla** (daha güvenli) - localStorage yerine
- **CSRF token** ekle
- **Token rotation:** Her refresh'te yeni refresh token ver
- **Database cleanup:** Süresi dolan token'ları temizle (scheduled job)
- **Rate limiting:** Refresh endpoint'ine koyun (abuse prevention)

HERHANGİ SORUNDA SOY! 🚀
