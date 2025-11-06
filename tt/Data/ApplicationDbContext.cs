using Microsoft.EntityFrameworkCore;
using tt.Models;
using Microsoft.EntityFrameworkCore;

namespace tt.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<UserAccount> UserAccounts { get; set; }
    }
}
