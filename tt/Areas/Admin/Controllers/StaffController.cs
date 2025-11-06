using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tt.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using System;

namespace tt.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class StaffController : Controller
    {
        private readonly DataContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public StaffController(DataContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: /Admin/Staff
        public async Task<IActionResult> Index()
        {
            var teachers = await _context.Teachers.OrderBy(t => t.FullName).ToListAsync();
            return View(teachers);
        }

        // GET: /Admin/Staff/Details/5
        // GET: /Admin/Staff/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            // Bước 1: Lấy thông tin giáo viên (không dùng Include nữa)
            var teacher = await _context.Teachers
                                        .FirstOrDefaultAsync(m => m.TeacherID == id);
            if (teacher == null) return NotFound();

            // Bước 2: Tải thông tin lương theo cách thủ công
            // Dùng Salary.TeacherID để tìm (cách này đúng với dữ liệu của bạn)
            teacher.Salary = await _context.Salarys
                                         .FirstOrDefaultAsync(s => s.TeacherID == teacher.TeacherID);

            // Bước 3: Tính toán lương (code này giữ nguyên)
            decimal? totalSalary = null;
            if (teacher.Salary != null) // <-- Bây giờ teacher.Salary sẽ có dữ liệu
            {
                totalSalary = teacher.Salary.BasicSalary + teacher.Salary.Bonus + (teacher.Salary.AllowanceMoney ?? 0) - teacher.Salary.BaohiemMoney;
            }
            ViewBag.TotalSalary = totalSalary;
            return View(teacher);
        }

        // GET: /Admin/Staff/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Admin/Staff/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("FullName,Gender,BirthDate,Phone,Email,Specialization,Experience,Description,Password,IsActive")] Teacher teacher, IFormFile? imageFile)
        {
            if (ModelState.IsValid)
            {
                teacher.CreatedAt = DateTime.Now;
                if (imageFile != null && imageFile.Length > 0)
                {
                    teacher.ImageUrl = await SaveImage(imageFile);
                }
                else
                {
                    teacher.ImageUrl = null;
                }
                _context.Add(teacher);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Thêm giáo viên thành công!";
                return RedirectToAction(nameof(Index));
            }
            return View(teacher);
        }
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var teacher = await _context.Teachers.FindAsync(id);
            if (teacher == null) return NotFound();
            teacher.Password = ""; // Không hiển thị password cũ
            return View(teacher);
        }

        // POST: /Admin/Staff/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("TeacherID,FullName,Gender,BirthDate,Phone,Email,ImageUrl,Specialization,Experience,Description,IsActive,CreatedAt")] Teacher teacher, IFormFile? imageFile, string? newPassword)
        {
            if (id != teacher.TeacherID) return NotFound();

            var teacherInDb = await _context.Teachers.AsNoTracking().FirstOrDefaultAsync(t => t.TeacherID == id);
            if (teacherInDb == null) return NotFound();

            ModelState.Remove("Password");

            if (ModelState.IsValid)
            {
                try
                {
                    if (imageFile != null && imageFile.Length > 0)
                    {
                        if (!string.IsNullOrEmpty(teacherInDb.ImageUrl))
                        {
                            DeleteImage(teacherInDb.ImageUrl); // Xóa ảnh cũ
                        }
                        teacher.ImageUrl = await SaveImage(imageFile); // Lưu ảnh mới, lấy đường dẫn /image/filename.jpg
                    }
                    else
                    {
                        teacher.ImageUrl = teacherInDb.ImageUrl; // Giữ ảnh cũ nếu không tải mới
                    }

                    if (!string.IsNullOrWhiteSpace(newPassword))
                    {
                        // !!! THAY BẰNG MÃ HÓA PASSWORD THỰC TẾ !!!
                        teacher.Password = newPassword;
                    }
                    else
                    {
                        teacher.Password = teacherInDb.Password; // Giữ password cũ
                    }

                    teacher.CreatedAt = teacherInDb.CreatedAt; // Giữ ngày tạo

                    _context.Update(teacher);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Cập nhật thông tin giáo viên thành công!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TeacherExists(teacher.TeacherID)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(teacher);
        }

        // GET: /Admin/Staff/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var teacher = await _context.Teachers.FirstOrDefaultAsync(m => m.TeacherID == id);
            if (teacher == null) return NotFound();
            return View(teacher);
        }

        // POST: /Admin/Staff/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var teacher = await _context.Teachers.FindAsync(id);
            if (teacher != null)
            {
                if (!string.IsNullOrEmpty(teacher.ImageUrl))
                {
                    DeleteImage(teacher.ImageUrl); // Xóa file ảnh
                }
                _context.Teachers.Remove(teacher);
            }
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Xóa giáo viên thành công!";
            return RedirectToAction(nameof(Index));
        }

        private bool TeacherExists(int id)
        {
            return _context.Teachers.Any(e => e.TeacherID == id);
        }

        // --- Helper Methods for Image Handling ---
        // Lưu ảnh vào wwwroot/image/ và trả về /image/uniqueFileName.jpg
        private async Task<string> SaveImage(IFormFile imageFile)
        {
            string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "image"); // Chỉ lưu vào wwwroot/image
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }
            string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(imageFile.FileName);
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(fileStream);
            }
            return "/image/" + uniqueFileName; // Trả về đường dẫn tương đối bắt đầu bằng /
        }

        // Xóa ảnh dựa trên đường dẫn tương đối (ví dụ: /image/uniqueFileName.jpg)
        private void DeleteImage(string relativeImagePath)
        {
            if (string.IsNullOrEmpty(relativeImagePath)) return;
            // relativeImagePath bắt đầu bằng '/', TrimStart để loại bỏ nó trước khi Combine
            string filePath = Path.Combine(_webHostEnvironment.WebRootPath, relativeImagePath.TrimStart('/'));
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }
    }
}