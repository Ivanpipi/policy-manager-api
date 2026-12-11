using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolicyManager.Api.Auth;

namespace PolicyManager.Api.Controllers;

public record LoginRequest([Required] string Username, [Required] string Password);

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController(TokenService tokens, IConfiguration config) : ControllerBase
{
    // Single demo user read from configuration. A real system would use ASP.NET Identity or an external provider.
    [HttpPost("token")]
    public ActionResult<TokenResponse> Token(LoginRequest request)
    {
        var user = config["DemoUser:Username"];
        var password = config["DemoUser:Password"];

        if (request.Username != user || request.Password != password)
            return Unauthorized();

        return Ok(tokens.CreateToken(request.Username));
    }
}
