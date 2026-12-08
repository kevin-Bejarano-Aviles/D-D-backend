namespace D_DProyect.Dtos.User
{
    public class UserRequestDTO
    {
        public virtual int Id { get; set; }
        public virtual string? Name { get; set; }
        public virtual string? Email { get; set; }
        public virtual string? Password { get; set; }
        public virtual bool UsePassport { get; set; }
    }
}
