using D_DProyect.Domain;
using Microsoft.EntityFrameworkCore;

namespace D_DProyect.Data
{
    public class UserRepository
    {
        private readonly ApplicationDbContext _context;

        public UserRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<User> CreateAsync(User user)
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        public async Task<User> GetById(int id)
        {
            return await _context.Users.FindAsync(id);
        }

        public async Task<IList<User>> GetAll()
        {
            return await _context.Users.ToListAsync();
        }
    }
}
