using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tt.Models;
using System.Threading.Tasks;
using System.Linq;
using System;
using Microsoft.AspNetCore.Http;
using tt.Services; // <-- Đã thêm using Service

namespace tt.Controllers
{
    public class PaymentController : Controller
    {
        private readonly DataContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly MomoService _momoService; // <-- Đã thêm MomoService

        // Constructor đã được cập nhật
        public PaymentController(
            DataContext context,
            IHttpContextAccessor httpContextAccessor,
            MomoService momoService) // <-- Đã thêm tham số momoService
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _momoService = momoService; // <-- Đã gán giá trị
        }

        // =================================================================
        // ACTION: HIỂN THỊ TRANG XÁC NHẬN THANH TOÁN (TẠO QR)
        // (Action này đã được cập nhật)
        // =================================================================
        [HttpGet]
        public async Task<IActionResult> Checkout(int enrollmentId)
        {
            // --- Kiểm tra đăng nhập ---
            var userId = _httpContextAccessor.HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Payment", new { id = enrollmentId }) });
            }

            // --- Lấy thông tin đăng ký (Enrollment) ---
            var enrollment = await _context.Enrollment
                .Include(e => e.CourseDetail)
                    .ThenInclude(cd => cd.Course)
                .FirstOrDefaultAsync(e => e.EnrollmentID == enrollmentId);

            // --- Kiểm tra (Validation) ---
            if (enrollment == null)
            {
                return NotFound("Không tìm thấy đơn đăng ký này.");
            }
            if (enrollment.UserID != userId.Value)
            {
                TempData["ErrorMessage"] = "Bạn không có quyền truy cập đơn đăng ký này.";
                return RedirectToAction("Index", "Home");
            }
            if (enrollment.PaymentStatus == 1)
            {
                TempData["SuccessMessage"] = "Bạn đã thanh toán khóa học này rồi.";
                return RedirectToAction("PaymentSuccess");
            }

            // === LOGIC GỌI MOMO BẮT ĐẦU TỪ ĐÂY ===

            // 1. Chuẩn bị thông tin cho MoMo
            string orderInfo = $"Thanh toán đơn đăng ký #{enrollment.EnrollmentID}";

            // *** DÒNG NÀY ĐÃ ĐƯỢC SỬA LỖI (bỏ ?? 0) ***
            long amount = (long)enrollment.CourseDetail.Price;

            // 2. Gọi MomoService để lấy URL thanh toán (hiện đang là link QR giả)
            string payUrl = _momoService.CreatePaymentRequest(enrollment.EnrollmentID, orderInfo, amount);

            // 3. Gửi URL này sang View để hiển thị
            ViewBag.QrCodeUrl = payUrl;

            // === KẾT THÚC LOGIC MOMO ===


            // Gửi model 'enrollment' (chứa thông tin khóa học) sang View
            return View(enrollment);
        }

        // =================================================================
        // ACTION: TRANG HIỂN THỊ KHI THANH TOÁN THÀNH CÔNG
        // =================================================================
        [HttpGet]
        public IActionResult PaymentSuccess()
        {
            return View();
        }

        // =================================================================
        // ACTION: XỬ LÝ THANH TOÁN (MÔ PHỎNG)
        // (Không còn được dùng trong luồng QR)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(int enrollmentId)
        {
            var userId = _httpContextAccessor.HttpContext.Session.GetInt32("UserID");
            if (userId == null) return RedirectToAction("Login", "Account");

            var enrollment = await _context.Enrollment
                .FirstOrDefaultAsync(e => e.EnrollmentID == enrollmentId);

            if (enrollment == null) return NotFound();
            if (enrollment.UserID != userId.Value) return Unauthorized();

            if (enrollment.PaymentStatus == 0)
            {
                enrollment.PaymentStatus = 1;
                enrollment.EnrollmentDate = DateTime.Now; // Cập nhật ngày thanh toán
                _context.Update(enrollment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Thanh toán thành công! Khóa học đã được thêm vào lịch học của bạn.";
            }

            return RedirectToAction("PaymentSuccess");
        }

        public IActionResult Index()
        {
            return View();
        }
    }
}