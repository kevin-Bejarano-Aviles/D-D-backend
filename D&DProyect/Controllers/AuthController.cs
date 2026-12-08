using System.Security.Claims;
using D_DProyect.Dtos.Auth;
using D_DProyect.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace D_DProyect.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IUserServices _userServices;

        public AuthController(IUserServices userServices)
        {
            _userServices = userServices;
        }

        [HttpPost("register")]
        public async Task<ActionResult> Register(RegisterRequestDTO request)
        {
            var user = await _userServices.Register(request);
            if (user == null) return Conflict(new { message = "El email ya está registrado." });

            return CreatedAtAction(nameof(PrincipalController.GetUser), "Principal", new { id = user.Id }, user);
        }

        [HttpPost("login")]
        public async Task<ActionResult> Login(LoginRequestDTO request)
        {
            var result = await _userServices.Login(request);
            if (result == null) return Unauthorized(new { message = "Email o contraseña incorrectos." });

            return Ok(result);
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<ActionResult> Me()
        {
            var sub = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(sub, out var id)) return Unauthorized();

            var user = await _userServices.GetById(id);
            if (user == null) return NotFound();

            return Ok(user);
        }
    }
}
