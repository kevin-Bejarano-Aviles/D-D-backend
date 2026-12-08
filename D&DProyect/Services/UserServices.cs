using D_DProyect.Data;
using D_DProyect.Domain;
using D_DProyect.Dtos.Auth;
using D_DProyect.Dtos.User;
using D_DProyect.Interfaces;
using D_DProyect.Services.Utilities;

namespace D_DProyect.Services
{
    public class UserServices : IUserServices
    {
        private readonly UserRepository _repository;
        private readonly ITokenService _tokenService;

        public UserServices(UserRepository repository, ITokenService tokenService)
        {
            _repository = repository;
            _tokenService = tokenService;
        }

        public async Task<UserResponseDTO?> Register(RegisterRequestDTO request)
        {
            var email = NormalizeEmail(request.Email);

            if (await _repository.EmailExists(email)) return null;

            var user = new User
            {
                Name = request.Name.Trim(),
                Email = email,
                Password = PasswordHasher.Hash(request.Password),
                UsePassport = false,
                CreatedDate = DateTime.UtcNow,
            };

            var result = await _repository.CreateAsync(user);

            return ToResponseDTO(result);
        }

        public async Task<AuthResponseDTO?> Login(LoginRequestDTO request)
        {
            var user = await _repository.GetByEmail(NormalizeEmail(request.Email));

            // Mismo resultado si no existe el email o si la contraseña está mal,
            // para no revelar qué emails están registrados.
            if (user == null || user.DeletedDate != null || !PasswordHasher.Verify(request.Password, user.Password))
                return null;

            var (token, expiresAt) = _tokenService.CreateToken(user);

            return new AuthResponseDTO
            {
                Token = token,
                ExpiresAt = expiresAt,
                User = ToResponseDTO(user),
            };
        }

        public async Task<IList<UserResponseDTO>> GetAll()
        {
            var usersDb = await _repository.GetAll();
            return usersDb.Select(ToResponseDTO).ToList();
        }

        public async Task<UserResponseDTO?> GetById(int id)
        {
            var userDb = await _repository.GetById(id);
            return userDb == null ? null : ToResponseDTO(userDb);
        }

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

        private static UserResponseDTO ToResponseDTO(User user)
        {
            return new UserResponseDTO
            {
                Id = user.Id,
                Email = user.Email,
                IsAdmin = user.IsAdmin,
                UserName = user.Name,
            };
        }
    }
}
