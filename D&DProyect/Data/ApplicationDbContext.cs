using D_DProyect.Domain;
using Microsoft.EntityFrameworkCore;

namespace D_DProyect.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>(user =>
            {
                user.Property(u => u.Name).HasMaxLength(100).IsRequired();
                user.Property(u => u.Email).HasMaxLength(256).IsRequired();
                user.HasIndex(u => u.Email).IsUnique();
            });
        }
    }
}
