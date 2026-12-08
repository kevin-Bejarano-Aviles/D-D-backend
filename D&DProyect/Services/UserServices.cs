using D_DProyect.Data;
using D_DProyect.Domain;
using D_DProyect.Dtos.User;
using D_DProyect.Interfaces;
using D_DProyect.Services.Utilities;

namespace D_DProyect.Services
{
    public class UserServices : IUserServices
    {
        private readonly UserRepository _repository;
        public UserServices(UserRepository repository)
        {
            _repository = repository;
        }

        public async Task<UserResponseDTO> CreateUser(UserRequestDTO userRequest)
        {
            var user = new User
            {
                Name = userRequest.Name,
                Email = userRequest.Email,
                Password =  PasswordHasher.Hash(userRequest.Password),
                UsePassport = false,
                CreatedDate = DateTime.Now,
            };

            var result = await _repository.CreateAsync(user);

            var userDTO = ToResponseDTO(result);

            return userDTO;
        }

        public async Task<IList<UserResponseDTO>> GetAll()
        {
            var usersDb = await _repository.GetAll();
            var usersDTO = usersDb.Select(ToResponseDTO);

            return usersDTO.ToList();
        }

        public async Task<UserResponseDTO> GetById(int id)
        {
            var userDb = await _repository.GetById(id);

            return ToResponseDTO(userDb);
        }

        private UserResponseDTO ToResponseDTO (User user)
        {
            var userResponseDTO = new UserResponseDTO
            {
                Id = user.Id,
                Email = user.Email,
                IsAdmin = user.IsAdmin,
                UserName = user.Name,
            };

            return userResponseDTO;
        }
    }
}
