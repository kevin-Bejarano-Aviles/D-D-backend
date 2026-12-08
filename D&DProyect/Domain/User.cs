namespace D_DProyect.Domain
{
    public class User
    {
        public virtual int Id { get; set; }
        public virtual string Name { get; set; } = string.Empty;
        public virtual string Email { get; set; } = string.Empty;
        public virtual string Password { get; set; } = string.Empty;
        public virtual bool IsAdmin { get; set; }
        // Reservado para login con Google a futuro.
        public virtual bool UsePassport { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? DeletedDate { get; set; }

    }
}
