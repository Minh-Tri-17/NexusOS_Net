using NexusOS.DAL.Models;
using NexusOS.Util;

namespace NexusOS.BLL.Services
{
    public class DevUserSeeder
    {
        private readonly NexusOsContext _context; // Dùng để truy cập vào DbContext

        public DevUserSeeder(NexusOsContext context)
        {
            _context = context;
        }

        public void Seed()
        {
            var ids = new List<Guid>()
            {
                new Guid("00000000-0000-0000-0100-000000000000"),
                new Guid("00000000-0000-0000-0200-000000000000"),
                new Guid("00000000-0000-0000-0300-000000000000"),
            };

            if (_context.Users.Any(u => ids.Contains(u.Id))) return;

            var users = new List<User>()
            {
                new  User
                {
                    Id = Guid.Parse("00000000-0000-0000-0100-000000000000"),
                    Username = "director100",
                    Email = "director.manager@nexusost.com",
                    PasswordHash = PasswordHasher.HashPassword("Director2026!#"),
                    UserStatus = UserStatus.Active.ToString()
                },
                new  User
                {
                    Id = Guid.Parse("00000000-0000-0000-0200-000000000000"),
                    Username = "hr200",
                    Email = "hr.manager@nexusost.com",
                    PasswordHash = PasswordHasher.HashPassword("HRManager2026!#"),
                    UserStatus = UserStatus.Active.ToString()
                },
                new  User
                {
                    Id = Guid.Parse("00000000-0000-0000-0300-000000000000"),
                    Username = "emp300",
                    Email = "emp.john@nexusost.com",
                    PasswordHash = PasswordHasher.HashPassword("Employee2026!#"),
                    UserStatus = UserStatus.Active.ToString()
                },
            };

            _context.Users.AddRange(users);
            _context.SaveChanges();
        }
    }
}
