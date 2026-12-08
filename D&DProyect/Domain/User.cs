namespace D_DProyect.Domain
{
    public class User
    {
        public virtual int Id { get; set; }
        public virtual string Name { get; set; }
        public virtual string Email { get; set;  }
        public virtual string Password { get; set; }
        public virtual bool IsAdmin { get; set; }
        public virtual bool UsePassport { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? DeletedDate { get; set; }

    }
}
