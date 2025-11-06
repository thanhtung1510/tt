using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tt.Models;
using System.Threading.Tasks;
using System.Linq;
using System;
using Microsoft.AspNetCore.Http;

namespace tt.Controllers
{
    public class CourseController : Controller
    {
        private readonly DataContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CourseController(DataContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        // =================================================================
        // ACTION 1: TRANG DANH SÁCH CÁC LỚP HỌC (ONLINE/OFFLINE)
        // (Giữ nguyên)
        // =================================================================
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var course = await _context.Courses.FirstOrDefaultAsync(c => c.CourseID == id);
            if (course == null) return NotFound();
            var allClasses = await _context.CourseDetails
                .Include(cd => cd.Teacher)
                .Where(cd => cd.CourseID == id && cd.Status == 0)
                .OrderBy(cd => cd.StartDate)
                .ToListAsync();
            ViewBag.OfflineClasses = allClasses.Where(cd => cd.ClassType == 1).ToList();
            ViewBag.OnlineClasses = allClasses.Where(cd => cd.ClassType == 0).ToList();
            return View(course);
        }

        // =================================================================
        // ACTION 2: TRANG CHI TIẾT CỦA MỘT LỚP HỌC CỤ THỂ
        // (Giữ nguyên)
        // =================================================================
        public async Task<IActionResult> ClassDetails(int? id)
        {
            if (id == null) return NotFound();
            var courseDetail = await _context.CourseDetails
                .Include(cd => cd.Teacher)
                .FirstOrDefaultAsync(m => m.CourseDetailID == id);
            if (courseDetail == null) return NotFound();
            return View(courseDetail);
        }

        // =================================================================
        // ACTION 3: XỬ LÝ ĐĂNG KÝ KHÓA HỌC (LOGIC MỚI)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(int courseDetailId)
        {
            // === BƯỚC 1: KIỂM TRA ĐĂNG NHẬP ===
            var userId = _httpContextAccessor.HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để thực hiện chức năng này.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("ClassDetails", "Course", new { id = courseDetailId }) });
            }

            // === BƯỚC 2: KIỂM TRA ĐIỀU KIỆN (ĐÃ ĐĂNG KÝ CHƯA?) ===
            // Lấy *tất cả* đăng ký của user này cho lớp này (bất kể đã trả tiền hay chưa)
            var existingEnrollment = await _context.Enrollment // <-- Đã sửa (không có 's')
                .FirstOrDefaultAsync(e => e.UserID == userId.Value && e.CourseDetailID == courseDetailId);

            if (existingEnrollment != null)
            {
                // -- Trường hợp 1: Đã đăng ký VÀ đã thanh toán thành công
                if (existingEnrollment.PaymentStatus == 1)
                {
                    TempData["ErrorMessage"] = "Bạn đã đăng ký và thanh toán lớp học này rồi.";
                    return RedirectToAction("ClassDetails", new { id = courseDetailId });
                }
                // -- Trường hợp 2: Đã đăng ký nhưng CHƯA thanh toán (PaymentStatus == 0)
                //    => Chuyển thẳng đến trang thanh toán của lần đăng ký đó.
                else
                {
                    TempData["WarningMessage"] = "Bạn đã đăng ký lớp này nhưng chưa hoàn tất. Đang chuyển đến trang thanh toán...";

                    // Chuyển đến trang thanh toán với ID đăng ký *đã có*
                    // *** ĐÂY LÀ THAY ĐỔI QUAN TRỌNG ***
                    return RedirectToAction("Checkout", "Payment", new { enrollmentId = existingEnrollment.EnrollmentID });
                }
            }

            // Nếu "existingEnrollment" là null (tức là chưa đăng ký bao giờ), thì mới tiếp tục...

            // === BƯỚC 3: KIỂM TRA TRÙNG LỊCH ===
            var userSchedule = await (from e in _context.Enrollment // <-- Đã sửa (không có 's')
                                      join s in _context.Schedules on e.CourseDetailID equals s.CourseDetailID
                                      where e.UserID == userId.Value && e.PaymentStatus == 1 // Chỉ check các lớp đã trả tiền
                                      select new { s.SessionStartTime, s.SessionEndTime }
                                        ).ToListAsync();

            var newClassSchedule = await _context.Schedules
                                            .Where(s => s.CourseDetailID == courseDetailId)
                                            .Select(s => new { s.SessionStartTime, s.SessionEndTime })
                                            .ToListAsync();
            bool isConflict = false;
            foreach (var newSession in newClassSchedule)
            {
                isConflict = userSchedule.Any(existing =>
                    newSession.SessionStartTime < existing.SessionEndTime &&
                    existing.SessionStartTime < newSession.SessionEndTime
                );
                if (isConflict) break;
            }

            // === BƯỚC 4: XỬ LÝ KẾT QUẢ ===
            if (isConflict)
            {
                // Trường hợp 1: Bị trùng lịch
                TempData["ErrorMessage"] = "Không thể đăng ký. Lịch học của lớp này bị trùng với lịch học hiện tại của bạn.";
                return RedirectToAction("ClassDetails", new { id = courseDetailId });
            }
            else
            {
                // Trường hợp 2: Hợp lệ, tạo đăng ký mới và chuyển sang trang thanh toán
                var newEnrollment = new Enrollment
                {
                    UserID = userId.Value,
                    CourseDetailID = courseDetailId,
                    EnrollmentDate = DateTime.Now,
                    PaymentStatus = 0 // <-- Trạng thái "Chờ thanh toán"
                };
                _context.Enrollment.Add(newEnrollment); // <-- Đã sửa (không có 's')
                await _context.SaveChangesAsync();

                // Chuyển hướng người dùng sang trang tạo QR Code
                // *** ĐÂY LÀ THAY ĐỔI QUAN TRỌNG ***
                return RedirectToAction("Checkout", "Payment", new { enrollmentId = newEnrollment.EnrollmentID });
            }
        }
    }
}