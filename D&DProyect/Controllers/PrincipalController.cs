using D_DProyect.Dtos.User;
using D_DProyect.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace D_DProyect.Controllers
{
    [ApiController]
    [Route("[controller]")]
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

        [HttpPost("user")]
        public async Task<ActionResult> RegistrarUser(UserRequestDTO userRequestDTO)
        {
            var user = await _userServices.CreateUser(userRequestDTO);

            return Ok(user);
        }

        [HttpGet("user")]
        public async Task<ActionResult> GetAllUsers()
        {
            var users = await _userServices.GetAll();
            return Ok(users);
        }
        
    }
}
