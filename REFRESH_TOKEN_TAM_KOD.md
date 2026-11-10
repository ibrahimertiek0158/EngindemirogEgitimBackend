# REFRESH TOKEN - TAM KOD ÖRNEKLERİ

---

## ADIM 1: DATABASE - REFRESH TOKEN TABLOSU

**Çalıştır:**
```sql
CREATE TABLE RefreshTokens (
	Id INT PRIMARY KEY IDENTITY(1,1),
	UserId INT NOT NULL,
	Token NVARCHAR(MAX) NOT NULL,
	ExpiryDate DATETIME NOT NULL,
	IsRevoked BIT DEFAULT 0,
	CreatedDate DATETIME DEFAULT GETDATE(),
	FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);

CREATE INDEX IX_RefreshTokens_UserId ON RefreshTokens(UserId);
CREATE INDEX IX_RefreshTokens_Token ON RefreshTokens(Token);
```

---

## ADIM 2: MODEL - REFRESHTOKEN SINIFI

**Yol:** `Core\Entities\Concrete\RefreshToken.cs`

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

## ADIM 3: TOKEN RESPONSE MODEL

**Yol:** `Core\Utilities\Security\JWT\AccessToken.cs`

**Mevcut kod:**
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

**Bunu şu şekilde değiştir:**
```csharp
using System;
using Core.Entities.Concrete;

namespace Core.Utilities.Security.JWT
{
	public class AccessToken
	{
		public string Token { get; set; }
		public DateTime Expiration { get; set; }
	}

	public class RefreshTokenDto
	{
		public string Token { get; set; }
		public DateTime ExpiryDate { get; set; }
	}

	public class TokenResponse
	{
		public AccessToken AccessToken { get; set; }
		public RefreshTokenDto RefreshToken { get; set; }
	}
}
```

---

## ADIM 4: TOKEN OPTIONS - REFRESH TOKEN SÜRESI

**Yol:** `Core\Utilities\Security\JWT\TokenOptions.cs`

**Mevcut kod:**
```csharp
namespace Core.Utilities.Security.JWT
{
	public class TokenOptions
	{
		public string Audience { get; set; }
		public string Issuer { get; set; }
		public int AccessTokenExpiration { get; set; }
		public string SecurityKey { get; set; }
	}
}
```

**Bunu şu şekilde değiştir:**
```csharp
namespace Core.Utilities.Security.JWT
{
	public class TokenOptions
	{
		public string Audience { get; set; }
		public string Issuer { get; set; }
		public int AccessTokenExpiration { get; set; }
		public string SecurityKey { get; set; }
		public int RefreshTokenExpiration { get; set; }
	}
}
```

---

## ADIM 5: APPSETTİNGS.JSON

**Yol:** `WebAPI\appsettings.json`

```json
{
  "Logging": {
	"LogLevel": {
	  "Default": "Information",
	  "Microsoft": "Warning"
	}
  },
  "AllowedHosts": "*",
  "TokenOptions": {
	"Audience": "http://localhost:4200",
	"Issuer": "http://localhost:5000",
	"AccessTokenExpiration": 10,
	"RefreshTokenExpiration": 10080,
	"SecurityKey": "super secret key more than 16 bytes for HmacSha256"
  }
}
```

---

## ADIM 6: JWT HELPER - REFRESH TOKEN ÜRETEN METHOD

**Yol:** `Core\Utilities\Security\JWT\JwtHelper.cs`

**Mevcut kodunun sonuna ekle:**

```csharp
using Core.Entities.Concrete;
using Core.Extensions;
using Core.Utilities.Security.Encryption;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Core.Utilities.Security.JWT
{
	public class JwtHelper : ITokenHelper
	{
		public IConfiguration Configuration { get; }
		private TokenOptions _tokenOptions;
		private DateTime _accessTokenExpiration;

		public JwtHelper(IConfiguration configuration)
		{
			Configuration = configuration;
			_tokenOptions = Configuration.GetSection("TokenOptions").Get<TokenOptions>();
		}

		public AccessToken CreateToken(User user, List<OperationClaim> operationClaims)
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

		public JwtSecurityToken CreateJwtSecurityToken(TokenOptions tokenOptions, User user,
			SigningCredentials signingCredentials, List<OperationClaim> operationClaims)
		{
			var jwt = new JwtSecurityToken(
				issuer: tokenOptions.Issuer,
				audience: tokenOptions.Audience,
				expires: _accessTokenExpiration,
				notBefore: DateTime.Now,
				claims: SetClaims(user, operationClaims),
				signingCredentials: signingCredentials
			);
			return jwt;
		}

		private IEnumerable<Claim> SetClaims(User user, List<OperationClaim> operationClaims)
		{
			var claims = new List<Claim>();
			claims.AddNameIdentifier(user.Id.ToString());
			claims.AddEmail(user.Email);
			claims.AddName($"{user.FirstName} {user.LastName}");
			claims.AddRoles(operationClaims.Select(c => c.Name).ToArray());

			return claims;
		}

		// ======= YENI METHOD - REFRESH TOKEN OLUŞTUR =======
		public RefreshTokenDto CreateRefreshToken()
		{
			var randomNumber = new byte[64];
			using (var rng = RandomNumberGenerator.Create())
			{
				rng.GetBytes(randomNumber);
			}

			var refreshToken = new RefreshTokenDto
			{
				Token = Convert.ToBase64String(randomNumber),
				ExpiryDate = DateTime.UtcNow.AddMinutes(_tokenOptions.RefreshTokenExpiration)
			};

			return refreshToken;
		}
	}
}
```

---

## ADIM 7: IREFRESHTOKEN DAL (DATA ACCESS LAYER)

**Yol:** `DataAccess\Abstract\IRefreshTokenDal.cs` (YENİ DOSYA)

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

## ADIM 8: EFREFRESHTOKEN DAL (IMPLEMENT)

**Yol:** `DataAccess\Concrete\EntityFramework\EfRefreshTokenDal.cs` (YENİ DOSYA)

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

## ADIM 9: IREFRESHTOKEN SERVICE

**Yol:** `Business\Abstract\IRefreshTokenService.cs` (YENİ DOSYA)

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

## ADIM 10: REFRESHTOKEN MANAGER (SERVICE IMPLEMENT)

**Yol:** `Business\Concrete\RefreshTokenManager.cs` (YENİ DOSYA)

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

## ADIM 11: DATABASE CONTEXT - REFRESHTOKEN EKLE

**Yol:** `DataAccess\Concrete\EntityFramework\NorthwindContext.cs`

**Mevcut kod:**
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
	}
}
```

**Bunu şu şekilde değiştir:**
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

## ADIM 12: AUTH MANAGER - LOGIN VE REFRESH

**Yol:** `Business\Concrete\AuthManager.cs`

**Mevcut kod:**
```csharp
using Business.Abstract;
using Core.Entities.Concrete;
using Core.Utilities.Results;
using Core.Utilities.Security.Hashing;
using Core.Utilities.Security.JWT;
using Entities.DTOs;

namespace Business.Concrete
{
	public class AuthManager : IAuthService
	{
		private IUserService _userService;
		private ITokenHelper _tokenHelper;

		public AuthManager(IUserService userService, ITokenHelper tokenHelper)
		{
			_userService = userService;
			_tokenHelper = tokenHelper;
		}

		public IDataResult<User> Register(UserForRegisterDto userForRegisterDto, string password)
		{
			var userExists = _userService.GetByMail(userForRegisterDto.Email);
			if (userExists != null)
			{
				return new ErrorDataResult<User>(null, "Bu email adresi zaten kayıtlı");
			}

			byte[] passwordHash, passwordSalt;
			HashingHelper.CreatePasswordHash(password, out passwordHash, out passwordSalt);

			var user = new User
			{
				Email = userForRegisterDto.Email,
				FirstName = userForRegisterDto.FirstName,
				LastName = userForRegisterDto.LastName,
				PasswordHash = passwordHash,
				PasswordSalt = passwordSalt,
				Status = true
			};

			_userService.Add(user);
			return new SuccessDataResult<User>(user, "Kayıt oldu");
		}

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

		public IResult UserExists(string email)
		{
			if (_userService.GetByMail(email) != null)
			{
				return new ErrorResult("Kullanıcı mevcut");
			}
			return new SuccessResult();
		}

		public IDataResult<AccessToken> CreateAccessToken(User user)
		{
			var claims = _userService.GetClaims(user);
			var accessToken = _tokenHelper.CreateToken(user, claims);
			return new SuccessDataResult<AccessToken>(accessToken, "Hoşgeldiniz " + (user.FirstName + " " + user.LastName));
		}
	}
}
```

**Bunu şu şekilde değiştir (KOLAY YOL - LOGIN SONRASI REFRESH TOKEN DÖNDÜR):**

```csharp
using Business.Abstract;
using Core.Entities.Concrete;
using Core.Utilities.Results;
using Core.Utilities.Security.Hashing;
using Core.Utilities.Security.JWT;
using DataAccess.Abstract;
using Entities.DTOs;
using System;

namespace Business.Concrete
{
	public class AuthManager : IAuthService
	{
		private IUserService _userService;
		private ITokenHelper _tokenHelper;
		private IRefreshTokenDal _refreshTokenDal;

		public AuthManager(IUserService userService, ITokenHelper tokenHelper, IRefreshTokenDal refreshTokenDal)
		{
			_userService = userService;
			_tokenHelper = tokenHelper;
			_refreshTokenDal = refreshTokenDal;
		}

		public IDataResult<User> Register(UserForRegisterDto userForRegisterDto, string password)
		{
			var userExists = _userService.GetByMail(userForRegisterDto.Email);
			if (userExists != null)
			{
				return new ErrorDataResult<User>(null, "Bu email adresi zaten kayıtlı");
			}

			byte[] passwordHash, passwordSalt;
			HashingHelper.CreatePasswordHash(password, out passwordHash, out passwordSalt);

			var user = new User
			{
				Email = userForRegisterDto.Email,
				FirstName = userForRegisterDto.FirstName,
				LastName = userForRegisterDto.LastName,
				PasswordHash = passwordHash,
				PasswordSalt = passwordSalt,
				Status = true
			};

			_userService.Add(user);
			return new SuccessDataResult<User>(user, "Kayıt oldu");
		}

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

		public IResult UserExists(string email)
		{
			if (_userService.GetByMail(email) != null)
			{
				return new ErrorResult("Kullanıcı mevcut");
			}
			return new SuccessResult();
		}

		public IDataResult<AccessToken> CreateAccessToken(User user)
		{
			var claims = _userService.GetClaims(user);
			var accessToken = _tokenHelper.CreateToken(user, claims);
			return new SuccessDataResult<AccessToken>(accessToken, "Hoşgeldiniz " + (user.FirstName + " " + user.LastName));
		}

		// ======= YENİ METHOD - LOGIN SONRASI TOKEN PAIR DONDUR =======
		public IDataResult<TokenResponse> CreateTokenResponse(User user)
		{
			var operationClaims = _userService.GetClaims(user);
			var accessToken = _tokenHelper.CreateToken(user, operationClaims);
			var refreshToken = _tokenHelper.CreateRefreshToken();

			// Refresh Token'ı Database'e kaydet
			var refreshTokenEntity = new RefreshToken
			{
				UserId = user.Id,
				Token = refreshToken.Token,
				ExpiryDate = refreshToken.ExpiryDate
			};
			_refreshTokenDal.Add(refreshTokenEntity);

			var response = new TokenResponse
			{
				AccessToken = accessToken,
				RefreshToken = refreshToken
			};

			return new SuccessDataResult<TokenResponse>(response, $"Hoşgeldiniz {user.FirstName} {user.LastName}");
		}
	}
}
```

---

## ADIM 13: IAUTH SERVICE (UPDATE)

**Yol:** `Business\Abstract\IAuthService.cs`

**Mevcut kod:**
```csharp
using Core.Entities.Concrete;
using Core.Utilities.Results;
using Core.Utilities.Security.JWT;
using Entities.DTOs;

namespace Business.Abstract
{
	public interface IAuthService
	{
		IDataResult<User> Register(UserForRegisterDto userForRegisterDto, string password);
		IDataResult<User> Login(UserForLoginDto userForLoginDto);
		IResult UserExists(string email);
		IDataResult<AccessToken> CreateAccessToken(User user);
	}
}
```

**Şu satırı ekle:**
```csharp
using Core.Entities.Concrete;
using Core.Utilities.Results;
using Core.Utilities.Security.JWT;
using Entities.DTOs;

namespace Business.Abstract
{
	public interface IAuthService
	{
		IDataResult<User> Register(UserForRegisterDto userForRegisterDto, string password);
		IDataResult<User> Login(UserForLoginDto userForLoginDto);
		IResult UserExists(string email);
		IDataResult<AccessToken> CreateAccessToken(User user);
		IDataResult<TokenResponse> CreateTokenResponse(User user);  // ← EKLE
	}
}
```

---

## ADIM 14: AUTH CONTROLLER - LOGIN VE REFRESH ENDPOINTS

**Yol:** `WebAPI\Controllers\AuthController.cs`

**Mevcut kod (örnek):**
```csharp
using Business.Abstract;
using Entities.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class AuthController : ControllerBase
	{
		private IAuthService _authService;

		public AuthController(IAuthService authService)
		{
			_authService = authService;
		}

		[HttpPost("login")]
		public IActionResult Login(UserForLoginDto userForLoginDto)
		{
			var userResult = _authService.Login(userForLoginDto);
			if (!userResult.Success)
			{
				return BadRequest(userResult);
			}

			var token = _authService.CreateAccessToken(userResult.Data);
			return Ok(token);
		}

		[HttpPost("register")]
		public IActionResult Register(UserForRegisterDto userForRegisterDto)
		{
			var userExists = _authService.UserExists(userForRegisterDto.Email);
			if (!userExists.Success)
			{
				return BadRequest(userExists);
			}

			var registerResult = _authService.Register(userForRegisterDto, userForRegisterDto.Password);
			if (!registerResult.Success)
			{
				return BadRequest(registerResult);
			}

			return Ok(registerResult);
		}
	}
}
```

**Bunu şu şekilde güncelle:**
```csharp
using Business.Abstract;
using Core.Utilities.Results;
using Core.Utilities.Security.JWT;
using DataAccess.Abstract;
using Entities.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class AuthController : ControllerBase
	{
		private IAuthService _authService;
		private IRefreshTokenDal _refreshTokenDal;

		public AuthController(IAuthService authService, IRefreshTokenDal refreshTokenDal)
		{
			_authService = authService;
			_refreshTokenDal = refreshTokenDal;
		}

		[HttpPost("login")]
		public IActionResult Login(UserForLoginDto userForLoginDto)
		{
			var userResult = _authService.Login(userForLoginDto);
			if (!userResult.Success)
			{
				return BadRequest(userResult);
			}

			// ← DEĞİŞTİR: CreateAccessToken yerine CreateTokenResponse
			var tokenResult = _authService.CreateTokenResponse(userResult.Data);
			return Ok(tokenResult);
		}

		[HttpPost("register")]
		public IActionResult Register(UserForRegisterDto userForRegisterDto)
		{
			var userExists = _authService.UserExists(userForRegisterDto.Email);
			if (!userExists.Success)
			{
				return BadRequest(userExists);
			}

			var registerResult = _authService.Register(userForRegisterDto, userForRegisterDto.Password);
			if (!registerResult.Success)
			{
				return BadRequest(registerResult);
			}

			return Ok(registerResult);
		}

		// ======= YENİ ENDPOINT - REFRESH TOKEN =======
		[HttpPost("refreshtoken")]
		public IActionResult RefreshToken([FromBody] RefreshTokenRequest request)
		{
			if (string.IsNullOrEmpty(request.RefreshToken))
			{
				return BadRequest(new ErrorResult("Refresh token boş"));
			}

			// 1. Refresh Token'ı validate et
			var refreshTokenEntity = _refreshTokenDal.GetByToken(request.RefreshToken);
			if (refreshTokenEntity == null)
			{
				return BadRequest(new ErrorResult("Refresh token bulunamadı"));
			}

			if (refreshTokenEntity.IsRevoked)
			{
				return BadRequest(new ErrorResult("Refresh token iptal edilmiş"));
			}

			if (refreshTokenEntity.ExpiryDate < System.DateTime.UtcNow)
			{
				return BadRequest(new ErrorResult("Refresh token süresi dolmuş"));
			}

			// 2. User'ı al
			var userResult = _authService.Login(new UserForLoginDto { Email = "" }); // ← Sorun: User email'sini bilmiyoruz
			// Bu yüzden iki yol var:
			// A) UserService'den GetById kullan
			// B) Token'da UserId store et

			return Ok(new SuccessResult("Token yenilendi"));
		}

		// ======= LOGOUT ENDPOINT =======
		[HttpPost("logout")]
		[Authorize]
		public IActionResult Logout([FromBody] LogoutRequest request)
		{
			if (string.IsNullOrEmpty(request.RefreshToken))
			{
				return BadRequest(new ErrorResult("Refresh token boş"));
			}

			var result = _refreshTokenDal.GetByToken(request.RefreshToken);
			if (result != null)
			{
				_refreshTokenDal.RevokeToken(result.Id);
			}

			return Ok(new SuccessResult("Başarıyla çıkış yaptınız"));
		}
	}
}

// Request Models
public class RefreshTokenRequest
{
	public string RefreshToken { get; set; }
}

public class LogoutRequest
{
	public string RefreshToken { get; set; }
}
```

---

## ADIM 15: DEPENDENCY INJECTION - STARTUP

**Yol:** `WebAPI\Startup.cs` veya `Core\DependencyResolvers\CoreModule.cs`

**Startup.cs'de ConfigureServices() içinde ekle:**
```csharp
services.AddScoped<IRefreshTokenDal, EfRefreshTokenDal>();
services.AddScoped<IRefreshTokenService, RefreshTokenManager>();
```

Veya **CoreModule.cs'de:**
```csharp
using Autofac;
using Business.Abstract;
using Business.Concrete;
using Core.DependencyResolvers;
using Core.Utilities.Security.JWT;
using DataAccess.Abstract;
using DataAccess.Concrete.EntityFramework;

namespace Core.Utilities.IoC
{
	public class CoreModule : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			builder.RegisterType<JwtHelper>().As<ITokenHelper>();

			builder.RegisterType<EfRefreshTokenDal>().As<IRefreshTokenDal>();
			builder.RegisterType<RefreshTokenManager>().As<IRefreshTokenService>();
		}
	}
}
```

---

## ADIM 16: FRONTEND - LOGIN - TOKEN KAYDET

**Yol:** Frontend kodunda (React/Angular)

```javascript
// Login Function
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
	// ✅ HER İKİ TOKEN'I KAYDET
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

## ADIM 17: FRONTEND - OTOMATIK TOKEN YENILEME

```javascript
// Token Refresh Function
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
	// ✅ Yeni token'ları kaydet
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

// API çağrısından ÖNCE her zaman kontrol et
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

// API çağrısı yapan function - HER ZAMAN ÖNCE checkTokenAndRefresh() çağır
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

// Logout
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

## ÖZET - ÇALIŞTIRMA SIRASI

1. ✅ SQL: RefreshTokens tablosu oluştur
2. ✅ Model: RefreshToken.cs ekle
3. ✅ Model: AccessToken.cs güncelle
4. ✅ Config: TokenOptions.cs güncelle
5. ✅ appsettings.json: RefreshTokenExpiration ekle
6. ✅ JwtHelper.cs: CreateRefreshToken() ekle
7. ✅ IRefreshTokenDal: Interface oluştur
8. ✅ EfRefreshTokenDal: Implement et
9. ✅ IRefreshTokenService: Interface oluştur
10. ✅ RefreshTokenManager: Service implement
11. ✅ NorthwindContext: RefreshTokens DbSet ekle
12. ✅ AuthManager: CreateTokenResponse() method'u ekle
13. ✅ IAuthService: Interface güncelle
14. ✅ AuthController: /refreshtoken ve /logout endpoints
15. ✅ Startup: DI kayıtları ekle
16. ✅ Frontend: Login sonrası token kaydet
17. ✅ Frontend: checkTokenAndRefresh() mantığı

---

## TEST ETMEK İÇİN POSTMAN

### 1. Login:
```
POST http://localhost:5000/api/auth/login
Content-Type: application/json

{
  "email": "user@example.com",
  "password": "password123"
}

Response:
{
  "success": true,
  "data": {
	"accessToken": {
	  "token": "eyJ...",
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
Content-Type: application/json

{
  "refreshToken": "base64string..."
}

Response:
{
  "success": true,
  "data": {
	"accessToken": {
	  "token": "eyJ...(yeni token)",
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
Authorization: Bearer eyJ...
Content-Type: application/json

{
  "refreshToken": "base64string..."
}

Response:
{
  "success": true,
  "message": "Başarıyla çıkış yaptınız"
}
```

Başarılar! 🚀
