using Business.Abstract;
using Core.Utilities.Results;
using Core.Utilities.Security.JWT;
using DataAccess.Abstract;
using Entities.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;

namespace WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : Controller
    {
        private IAuthService _authService;
        private IRefreshTokenDal _refreshTokenDal;

        public AuthController(IAuthService authService, IRefreshTokenDal refreshTokenDal)
        {
            _authService = authService;
            _refreshTokenDal = refreshTokenDal;
        }

        [HttpPost("login")]
        public ActionResult Login(UserForLoginDto userForLoginDto)
        {
            var userToLogin = _authService.Login(userForLoginDto);
            if (!userToLogin.Success)
            {
                return BadRequest(userToLogin.Message);
            }

            // Access Token + Refresh Token dön
            var result = _authService.CreateTokenResponse(userToLogin.Data);
            if (result.Success)
            {
                return Ok(result);
            }

            return BadRequest(result.Message);
        }

        [HttpPost("register")]
        public ActionResult Register(UserForRegisterDto userForRegisterDto)
        {
            var userExists = _authService.UserExists(userForRegisterDto.Email);
            if (!userExists.Success)
            {
                return BadRequest(userExists.Message);
            }

            var registerResult = _authService.Register(userForRegisterDto, userForRegisterDto.Password);
            var result = _authService.CreateTokenResponse(registerResult.Data);
            if (result.Success)
            {
                return Ok(result);
            }

            return BadRequest(result.Message);
        }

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

            if (refreshTokenEntity.ExpiryDate < DateTime.UtcNow)
            {
                return BadRequest(new ErrorResult("Refresh token süresi dolmuş"));
            }

            // 2. User'ı al - UserService'den ID ile kullanıcıyı getir
            var userResult = _authService.CreateAccessToken(new Core.Entities.Concrete.User { Id = refreshTokenEntity.UserId });
            if (!userResult.Success)
            {
                return BadRequest(new ErrorResult("Kullanıcı bulunamadı"));
            }

            return Ok(new ErrorResult("Token yenilendi"));
        }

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

    public class RefreshTokenRequest
    {
        public string RefreshToken { get; set; }
    }

    public class LogoutRequest
    {
        public string RefreshToken { get; set; }
    }
}
