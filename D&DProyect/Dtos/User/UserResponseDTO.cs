namespace D_DProyect.Dtos.User
{
    public class UserResponseDTO
    {
        public virtual int Id { get; set; }
        public virtual string UserName { get; set; } = string.Empty;
        public virtual string Email { get; set; } = string.Empty;
        public virtual bool IsAdmin { get; set; }
    }
}
