using Microsoft.EntityFrameworkCore;
using tt.Areas.Admin.Models;

namespace tt.Models
{
    public class DataContext : DbContext
    {
      
        internal object Book;

        public DataContext(DbContextOptions<DataContext> options) : base(options)
        {

        }
        public DbSet<Menu> Menus { get; set; }
        public DbSet<Post> Posts { get; set; }
        public DbSet<UserAccount> UserAccounts { get; set; }
        public DbSet<AdminAccount> AdminAccounts { get; set; }
        public DbSet<Book> Books { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
        public DbSet<Cart> Carts { get; set; }

        public DbSet<AdminMenu> AdminMenus { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<CourseDetail> CourseDetails { get; set; }
    
        public DbSet<Enrollment> Enrollment { get; set; }
        public DbSet<Teacher> Teachers { get; set; }
        public DbSet<Salary> Salarys { get; set; }
        
        public DbSet<TeacherReview> TeacherReviews { get; set; }
        public DbSet<TeachingSchedule> TeachingSchedules { get; set; }

        public DbSet<ContactSubmission> ContactSubmissions { get; set; }

        public DbSet<PostComment> PostComments { get; set; }

        public DbSet<BookReview> BookReviews { get; set; }

        public DbSet<Schedule> Schedules { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }

        
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder); // Luôn gọi dòng này trước

            // === THÊM DÒNG NÀY VÀO ===
            modelBuilder.Entity<Schedule>().ToTable("Schedule");
            // === HẾT PHẦN THÊM ===

            // (Bạn có thể đã có các dòng .ToTable("...") khác ở đây cho các bảng khác)
            // modelBuilder.Entity<Course>().ToTable("Course");
            // modelBuilder.Entity<Teacher>().ToTable("Teacher");
            // ...
        }
    }
}
