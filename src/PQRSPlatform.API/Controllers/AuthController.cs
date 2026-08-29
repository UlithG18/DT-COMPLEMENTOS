using Microsoft.AspNetCore.Mvc;
using PQRSPlatform.Application.DTOs;
using PQRSPlatform.Application.Services;

namespace PQRSPlatform.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] AuthRequest request)
    {
        if (HttpContext.Items["TenantId"] is not Guid)
            return BadRequest(new { message = "Workspace ID is required. Please provide a valid tenant in the form." });

        try
        {
            var result = await _authService.LoginAsync(request);
            if (result is null)
                return Unauthorized(new { message = "Invalid email or password." });

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (HttpContext.Items["TenantId"] is not Guid)
            return BadRequest(new { message = "Workspace ID is required. Please provide a valid tenant in the form." });

        try
        {
            var authRequest = new AuthRequest
            {
                Email = request.Email,
                Password = request.Password
            };

            var result = await _authService.RegisterAsync(authRequest, request.FullName, request.Role);
            return CreatedAtAction(nameof(Register), result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
