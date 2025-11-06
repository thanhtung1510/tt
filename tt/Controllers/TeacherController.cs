using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tt.Data; // Giả sử DbContext của bạn ở đây
using tt.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http; // Cần thiết để dùng Session

namespace tt.Controllers
{
    public class TeacherController : Controller
    {
        private readonly DataContext _context;

        // Tiêm DbContext và IHttpContextAccessor để truy cập Session
        public TeacherController(DataContext context)
        {
            _context = context;
        }

        // GET: /Teacher/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var teacher = await _context.Teachers
                .Include(t => t.Reviews) // Tải các đánh giá
                    .ThenInclude(r => r.User) // Tải thông tin người dùng đã đánh giá
                .FirstOrDefaultAsync(t => t.TeacherID == id);

            if (teacher == null)
            {
                return NotFound();
            }

            // Sắp xếp đánh giá, mới nhất lên trên
            teacher.Reviews = teacher.Reviews.OrderByDescending(r => r.CreatedAt).ToList();

            return View(teacher);
        }

        // POST: /Teacher/SubmitReview
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview(int TeacherID, int Rating, string Comment)
        {
            // Bước 1: Lấy UserID từ Session để biết ai đang đánh giá
            var userId = HttpContext.Session.GetInt32("UserId");

            // Bước 2: Kiểm tra xem người dùng đã đăng nhập chưa
            if (userId == null)
            {
                // Nếu chưa, chuyển hướng họ đến trang Đăng nhập
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để gửi đánh giá.";
                return RedirectToAction("Login", "Account");
            }

            // Bước 3: Tạo đối tượng Review mới
            var review = new TeacherReview
            {
                TeacherID = TeacherID,
                UserID = userId.Value, // Lấy giá trị int từ int?
                Rating = Rating,
                Comment = Comment,
                CreatedAt = DateTime.Now,
                IsApproved = true // Mặc định duyệt, hoặc set = false để admin duyệt
            };

            // Bước 4: Lưu vào Database
            _context.TeacherReviews.Add(review);
            await _context.SaveChangesAsync();

            // Bước 5: Quay lại trang chi tiết của giáo viên
            return RedirectToAction("Details", new { id = TeacherID });
        }
    }
}
