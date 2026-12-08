using D_DProyect.Dtos.Auth;
using D_DProyect.Dtos.User;

namespace D_DProyect.Interfaces
{
    public interface IUserServices
    {
        // Devuelve null si el email ya está registrado.
        Task<UserResponseDTO?> Register(RegisterRequestDTO request);
        // Devuelve null si el email o la contraseña no coinciden.
        Task<AuthResponseDTO?> Login(LoginRequestDTO request);
        Task<UserResponseDTO?> GetById(int id);
        Task<IList<UserResponseDTO>> GetAll();
    }
}
