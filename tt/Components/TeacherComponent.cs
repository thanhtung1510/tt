using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using tt.Models;
using tt.Data; // <-- THAY THẾ bằng namespace DataContext.cs của bạn


namespace tt.Components
{
    public class TeacherComponent : ViewComponent
    {
        // 1. Khai báo DbContext
        private readonly DataContext _context;

        // 2. Tiêm (Inject) DbContext vào constructor
        public TeacherComponent(DataContext context)
        {
            _context = context;
        }

        // 3. Phương thức chính để thực thi logic
        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Truy vấn SQL để lấy thông tin cơ bản của 3 giáo viên
            var teachers = await _context.Teachers
                .Select(t => new Teacher // Chỉ lấy các trường cần thiết
                {
                    TeacherID = t.TeacherID,
                    FullName = t.FullName,
                    Specialization = t.Specialization,
                    Experience = t.Experience,
                    ImageUrl = t.ImageUrl // Giả định có trường ImageUrl
                })
                .Take(4) // Giới hạn 3 người như trong ảnh mẫu
                .ToListAsync();

            // 4. Trả về View cùng với model (danh sách teachers)
            // Nó sẽ tự động tìm file: /Views/Shared/Components/Teacher/Default.cshtml
            return View(teachers);
        }
    }
}