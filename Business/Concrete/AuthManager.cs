using Business.Abstract;
using Core.Entities.Concrete;
using Core.Utilities.Results;
using Core.Utilities.Security.Hashing;
using Core.Utilities.Security.JWT;
using DataAccess.Abstract;
using Entities.DTOs;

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
            // Adım 1: Email'in zaten kayıtlı olup olmadığını kontrol et
            var userExists = _userService.GetByMail(userForRegisterDto.Email);
            if (userExists != null)
            {
                return new ErrorDataResult<User>(null, "Bu email adresi zaten kayıtlı");
            }

            // Adım 2: Şifreyi hashle
            byte[] passwordHash, passwordSalt;
            HashingHelper.CreatePasswordHash(password, out passwordHash, out passwordSalt);

            // Adım 3: Yeni kullanıcı nesnesi oluştur
            var user = new User
            {
                Email = userForRegisterDto.Email,
                FirstName = userForRegisterDto.FirstName,
                LastName = userForRegisterDto.LastName,
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Status = true
            };

            // Adım 4: Veritabanına ekle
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

        public IDataResult<TokenResponse> CreateTokenResponse(User user)
        {
            var operationClaims = _userService.GetClaims(user);
            var accessToken = _tokenHelper.CreateToken(user, operationClaims);
            var refreshToken = _tokenHelper.CreateRefreshToken();

            // Refresh Token'ı veritabanına kaydet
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
