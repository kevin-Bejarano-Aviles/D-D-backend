using D_DProyect.Domain;
using D_DProyect.Dtos.User;

namespace D_DProyect.Interfaces
{
    public interface IUserServices
    {
        Task<UserResponseDTO> CreateUser(UserRequestDTO userRequest);
        Task<UserResponseDTO> GetById(int id);
        Task<IList<UserResponseDTO>> GetAll();



    }
}
