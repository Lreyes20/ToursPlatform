using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ToursPlatform.Models;
using ToursPlatform.Services;

namespace ToursPlatform.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class ApiAuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    JwtApiService jwt) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<TokenApiResponse>>> Login([FromBody] LoginApiRequest req)
    {
        var user = await userManager.FindByEmailAsync(req.Email);
        if (user is null || !user.Activo)
            return Unauthorized(ApiResponse<TokenApiResponse>.Fallo("Credenciales inválidas."));

        var res = await signInManager.CheckPasswordSignInAsync(user, req.Password, lockoutOnFailure: true);
        if (res.IsLockedOut)
            return StatusCode(StatusCodes.Status423Locked, ApiResponse<TokenApiResponse>.Fallo("Cuenta bloqueada por múltiples intentos fallidos."));
        if (!res.Succeeded)
            return Unauthorized(ApiResponse<TokenApiResponse>.Fallo("Credenciales inválidas."));

        var roles = await userManager.GetRolesAsync(user);
        return Ok(ApiResponse<TokenApiResponse>.Ok(jwt.GenerarToken(user, roles)));
    }

    [HttpGet("me")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public IActionResult Me()
    {
        return Ok(ApiResponse<object>.Ok(new
        {
            Id = User.FindFirstValue(ClaimTypes.NameIdentifier),
            Email = User.FindFirstValue(ClaimTypes.Email),
            Nombre = User.FindFirstValue(ClaimTypes.Name),
            Roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList()
        }));
    }
}
