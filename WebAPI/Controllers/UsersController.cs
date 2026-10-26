using Business.Abstract;
using Core.Entities.Concrete;
using Entities.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet("getall")]
        public IActionResult GetAll()
        {
            var result = _userService.GetAll();
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }

        [HttpGet("getbyid")]
        public IActionResult GetById(int id)
        {
            var result = _userService.GetById(id);
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }

        [HttpGet("getclaimsbyuser")]
        public IActionResult GetClaimsByUser(int userId)
        {
            var result = _userService.GetClaimsByUserId(userId);
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }

        [HttpGet("getallclaims")]
        public IActionResult GetAllClaims()
        {
            var result = _userService.GetAllClaims();
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }

        [HttpPost("addclaim")]
        public IActionResult AddClaim(UserOperationClaim userOperationClaim)
        {
            var result = _userService.AddUserClaim(userOperationClaim);
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }

        [HttpPost("deleteclaim")]
        public IActionResult DeleteClaim(UserOperationClaim userOperationClaim)
        {
            var result = _userService.DeleteUserClaim(userOperationClaim);
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }

        [HttpPost("updateuserclaims")]
        public IActionResult UpdateUserClaims(UserRolesDto userRolesDto)
        {
            var result = _userService.UpdateUserClaims(userRolesDto.UserId, userRolesDto.OperationClaimIds);
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }
    }
}