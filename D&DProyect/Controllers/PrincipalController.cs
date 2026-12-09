using D_DProyect.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace D_DProyect.Controllers
{
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    [Authorize]
    public class PrincipalController : ControllerBase
    {
        private readonly IUserServices _userServices;

        public PrincipalController(IUserServices userServices)
        {
            _userServices = userServices;
        }

        [HttpGet("user/{id}")]
        public async Task<ActionResult> GetUser(int id)
        {
            var user = await _userServices.GetById(id);
            if (user == null) return NotFound();
            return Ok(user);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("user")]
        public async Task<ActionResult> GetAllUsers()
        {
            var users = await _userServices.GetAll();
            return Ok(users);
        }
    }
}
