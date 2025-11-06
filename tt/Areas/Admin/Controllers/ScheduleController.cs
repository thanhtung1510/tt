using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tt.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using System;

namespace tt.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ScheduleController : Controller
    {
        private readonly DataContext _context;

        public ScheduleController(DataContext context)
        {
            _context = context;
        }

        // =============================================================
        // GET: /Admin/Schedule/Index (Admin View)
        // =============================================================
        public async Task<IActionResult> Index()
        {
            var pendingShifts = await _context.Schedules
                .Include(s => s.Teacher)
                .Include(s => s.CourseDetail).ThenInclude(cd => cd.Course)
                .Include(s => s.TargetSchedule).ThenInclude(ts => ts.Teacher)
                .Where(s => s.SessionStatus == 1 && s.SessionStartTime > DateTime.Now)
                .OrderBy(s => s.SessionStartTime)
                .ToListAsync();

            var historyShifts = await _context.Schedules
                .Include(s => s.Teacher)
                .Include(s => s.CourseDetail).ThenInclude(cd => cd.Course)
                .Where(s => s.SessionStatus == 2 || s.SessionStatus == 3)
                .OrderByDescending(s => s.SessionStartTime)
                .Take(50)
                .ToListAsync();

            ViewBag.PendingShifts = pendingShifts;
            ViewBag.HistoryShifts = historyShifts;

            return View();
        }

        // =============================================================
        // POST: /Admin/Schedule/Approve/{id} (DUYỆT)
        // =============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var requestShift = await _context.Schedules.FindAsync(id);

            if (requestShift == null || requestShift.SessionStatus != 1)
            {
                TempData["Error"] = "Lỗi: Yêu cầu không tồn tại hoặc không ở trạng thái chờ duyệt.";
                return RedirectToAction(nameof(Index));
            }

            // Ca đang chờ duyệt (requestShift) sẽ luôn trở thành bản ghi LỊCH SỬ (Status 2)
            requestShift.SessionStatus = 2; // Đã Duyệt (Đi vào lịch sử)

            if (requestShift.TargetScheduleID.HasValue)
            {
                // === CASE 1: DUYỆT ĐỔI CA (SWAP) ===
                var targetShift = await _context.Schedules.FindAsync(requestShift.TargetScheduleID.Value);

                if (targetShift == null || targetShift.SessionStatus != 0)
                {
                    TempData["Error"] = "Lỗi: Không tìm thấy ca đổi hoặc ca này không phải ca cố định.";
                    // Khôi phục requestShift về Status 0 nếu có lỗi để tránh mất ca
                    requestShift.SessionStatus = 0;
                    _context.Schedules.Update(requestShift);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }

                // ⭐ BƯỚC THAY ĐỔI CỐ ĐỊNH: Hoán đổi TeacherID giữa hai ca cố định
                int originalTeacherAId = requestShift.TeacherID;
                int originalTeacherBId = targetShift.TeacherID;

                // Ca yêu cầu (requestShift) đã thành LỊCH SỬ (Status 2) cho GV xin đổi.

                // Ca mục tiêu (targetShift) bây giờ là ca cố định mới của GV xin đổi
                targetShift.TeacherID = originalTeacherAId;
                targetShift.SessionStatus = 0; // Chắc chắn là Status 0
                targetShift.TargetScheduleID = null;
                targetShift.ChangeReason = null;

                // ⭐ TẠO CA CỐ ĐỊNH MỚI CHO GV DẠY THAY
                // Đây là ca (copy của requestShift) mà GV dạy thay phải dạy
                var newShiftForTeacherB = new Schedule
                {
                    CourseDetailID = requestShift.CourseDetailID,
                    TeacherID = originalTeacherBId, // GV B (người được swap)
                    SessionStartTime = requestShift.SessionStartTime,
                    SessionEndTime = requestShift.SessionEndTime,
                    Location = requestShift.Location,
                    SessionStatus = 0, // Ca Cố Định mới cho GV B
                    // Copy tất cả các trường cần thiết khác (nếu có)
                };

                _context.Schedules.Update(targetShift);
                _context.Schedules.Add(newShiftForTeacherB);

                TempData["Success"] = "Đã DUYỆT thành công yêu cầu đổi ca. Lịch đã được cập nhật.";

            }
            else
            {
                // === CASE 2: DUYỆT XIN NGHỈ (TIME OFF) ===
                // Ca này (requestShift) được duyệt nghỉ và đi vào lịch sử (Status 2).
                // Không cần tạo ca Status 0 mới, vì GV đã được nghỉ ca này.
                TempData["Success"] = "Đã DUYỆT thành công yêu cầu xin nghỉ. Yêu cầu đã chuyển vào lịch sử.";
            }

            _context.Schedules.Update(requestShift); // Cập nhật Status 2 cho bản ghi gốc
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // =============================================================
        // POST: /Admin/Schedule/Reject/{id} (TỪ CHỐI)
        // =============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var requestShift = await _context.Schedules.FindAsync(id);

            if (requestShift == null || requestShift.SessionStatus != 1)
            {
                TempData["Error"] = "Lỗi: Yêu cầu không tồn tại hoặc không ở trạng thái chờ duyệt.";
                return RedirectToAction(nameof(Index));
            }

            // ⭐ 1. TẠO BẢN GHI LỊCH SỬ: Bản ghi yêu cầu (requestShift) chuyển thành Status 3
            requestShift.SessionStatus = 3; // Bị Từ Chối (Đi vào lịch sử)

            // ⭐ 2. KHÔI PHỤC CA CỐ ĐỊNH: Tạo một bản ghi mới Status 0
            var restoredShift = new Schedule
            {
                CourseDetailID = requestShift.CourseDetailID,
                TeacherID = requestShift.TeacherID,
                SessionStartTime = requestShift.SessionStartTime,
                SessionEndTime = requestShift.SessionEndTime,
                Location = requestShift.Location,
                SessionStatus = 0, // Trở lại lịch CỐ ĐỊNH
                // Copy các trường cần thiết khác
            };

            _context.Schedules.Update(requestShift); // Cập nhật Status 3 cho bản ghi gốc
            _context.Schedules.Add(restoredShift);    // Thêm lại ca cố định Status 0

            await _context.SaveChangesAsync();

            TempData["Error"] = "Đã TỪ CHỐI yêu cầu. Ca học đã được khôi phục về lịch cố định và yêu cầu chuyển vào lịch sử.";
            return RedirectToAction(nameof(Index));
        }
    }
}