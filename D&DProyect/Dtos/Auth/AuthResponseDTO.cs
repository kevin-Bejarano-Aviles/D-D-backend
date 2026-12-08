using D_DProyect.Dtos.User;

namespace D_DProyect.Dtos.Auth
{
    public class AuthResponseDTO
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public UserResponseDTO User { get; set; } = new();
    }
}
