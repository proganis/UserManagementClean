using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserManagement.Application.Common.Interfaces;
using UserManagement.Application.Users;

namespace UserManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterUserRequest request)
    {
        var result = await _userService.RegisterAsync(
            request.Username,
            request.Email,
            request.Phone,
            request.FullName,
            request.Password,
            request.DateOfBirth,
            request.TermsVersion,
            request.PrivacyPolicyVersion,
            request.MarketingOptIn,
            request.IpAddress,
            request.DeviceIdentifier);
            
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.ErrorMessage);
    }

    [Authorize]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetProfile(Guid id)
    {
        var result = await _userService.GetProfileAsync(id);
        return result.IsSuccess ? Ok(result.Value) : NotFound(result.ErrorMessage);
    }

    [Authorize]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProfile(Guid id, UpdateUserProfileRequest request)
    {
        if (id != request.UserId) return BadRequest("ID mismatch");
        var result = await _userService.UpdateProfileAsync(id, request.FullName, request.DateOfBirth, request.Version);
        return result.IsSuccess ? Ok() : BadRequest(result.ErrorMessage);
    }

    [Authorize]
    [HttpPost("{id}/change-password")]
    public async Task<IActionResult> ChangePassword(Guid id, ChangePasswordRequest request)
    {
        if (id != request.UserId) return BadRequest("ID mismatch");
        var result = await _userService.ChangePasswordAsync(id, request.CurrentPassword, request.NewPassword);
        return result.IsSuccess ? Ok() : BadRequest(result.ErrorMessage);
    }

    [Authorize(Roles = "Admin,UserStatusManage")]
    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, UpdateUserStatusRequest request)
    {
        if (id != request.UserId) return BadRequest("ID mismatch");
        var result = await _userService.UpdateStatusAsync(id, request.NewStatus, request.Reason);
        return result.IsSuccess ? Ok() : BadRequest(result.ErrorMessage);
    }

    [Authorize(Roles = "Admin,RoleManage")]
    [HttpPost("{id}/roles")]
    public async Task<IActionResult> AssignRole(Guid id, AssignRoleRequest request)
    {
        if (id != request.UserId) return BadRequest("ID mismatch");
        var result = await _userService.AssignRoleAsync(id, request.Role);
        return result.IsSuccess ? Ok() : BadRequest(result.ErrorMessage);
    }

    [Authorize(Roles = "Admin,UserRead")]
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] SearchUsersRequest request)
    {
        var result = await _userService.SearchAsync(
            request.SearchTerm,
            request.Status,
            request.Page,
            request.PageSize,
            request.SortBy,
            request.SortDescending);
            
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.ErrorMessage);
    }
}
