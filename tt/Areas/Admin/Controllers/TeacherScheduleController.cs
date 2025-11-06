using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using tt.Models;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;

namespace tt.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Teacher")]
    public class TeacherScheduleController : Controller
    {
        private readonly DataContext _context;

        public TeacherScheduleController(DataContext context)
        {
            _context = context;
        }

        // =============================================================
        // GET: /Admin/TeacherSchedule/Index
        // =============================================================
        public async Task<IActionResult> Index()
        {
            var teacherIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(teacherIdString, out int teacherId))
            {
                return Unauthorized("Lỗi xác thực: Không thể xác định ID giáo viên.");
            }

            // Tải Lịch cố định (Status 0) & Chờ duyệt (Status 1)
            var myActiveSchedules = await _context.Schedules
                .Include(s => s.CourseDetail).ThenInclude(cd => cd.Course)
                .Include(s => s.TargetSchedule)
                    .ThenInclude(ts => ts.Teacher)
                .Where(s => s.TeacherID == teacherId && s.SessionStartTime > DateTime.Now
                         && (s.SessionStatus == 0 || s.SessionStatus == 1))
                .OrderBy(s => s.SessionStartTime)
                .ToListAsync();

            // ⭐ Tải Lịch sử (Status 2: Đã Duyệt, 3: Từ Chối)
            var historySchedules = await _context.Schedules
                .Include(s => s.CourseDetail).ThenInclude(cd => cd.Course)
                .Include(s => s.TargetSchedule)
                    .ThenInclude(ts => ts.Teacher)
                // Lọc chính xác các Status 2 hoặc 3
                .Where(s => s.TeacherID == teacherId && (s.SessionStatus == 2 || s.SessionStatus == 3))
                .OrderByDescending(s => s.SessionStartTime)
                .ToListAsync();

            ViewBag.ConfirmedShifts = myActiveSchedules.Where(s => s.SessionStatus == 0).ToList();
            ViewBag.PendingRequests = myActiveSchedules.Where(s => s.SessionStatus == 1).ToList();
            ViewBag.HistoryShifts = historySchedules;

            // Lấy danh sách các ca CỐ ĐỊNH (Status 0) của GV khác để ĐỔI
            var swapSource = await _context.Schedules
                .Include(s => s.Teacher)
                .Include(s => s.CourseDetail)
                .Where(s => s.TeacherID != teacherId &&
                             s.SessionStartTime > DateTime.Now &&
                             s.SessionStatus == 0 &&
                             s.Teacher != null && s.CourseDetail != null)
                .OrderBy(s => s.SessionStartTime)
                .Select(s => new {
                    TargetScheduleID = s.ScheduleID,
                    DisplayText = $"{s.Teacher.FullName} - {s.CourseDetail.ClassTitle} - {s.SessionStartTime:g}"
                })
                .ToListAsync();

            ViewBag.SwapOptions = new SelectList(swapSource, "TargetScheduleID", "DisplayText");

            return View();
        }

        // =============================================================
        // POST: /Admin/TeacherSchedule/RequestChange
        // =============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestChange(int scheduleID, string changeReason, int? targetScheduleID)
        {
            var shiftToChange = await _context.Schedules.FindAsync(scheduleID);

            if (shiftToChange == null || shiftToChange.SessionStatus != 0 || string.IsNullOrWhiteSpace(changeReason))
            {
                TempData["Error"] = "Lỗi: Ca học không hợp lệ hoặc lý do không được để trống.";
                return RedirectToAction(nameof(Index));
            }

            // Chuyển ca cố định thành ĐANG CHỜ (Status = 1)
            shiftToChange.SessionStatus = 1;
            shiftToChange.ChangeReason = changeReason;
            shiftToChange.TargetScheduleID = (targetScheduleID.HasValue && targetScheduleID > 0) ? targetScheduleID : null;

            _context.Schedules.Update(shiftToChange);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Yêu cầu của bạn đã được gửi đến Admin!";
            return RedirectToAction(nameof(Index));
        }
    }
}