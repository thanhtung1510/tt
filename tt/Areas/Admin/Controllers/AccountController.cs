using Microsoft.AspNetCore.Mvc;
using tt.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using System;
using tt.Areas.Admin.Models; // 🌟 Đảm bảo using file Model

namespace tt.Areas.Admin.Controllers
{
    [Area("Admin")]
    [AllowAnonymous]
    public class AccountController : Controller
    {
        private readonly DataContext _context;

        public AccountController(DataContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return View(); // Trả về View trống
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            // 🌟 ModelState.IsValid sẽ kiểm tra các [Required] trong LoginViewModel
            if (!ModelState.IsValid)
            {
                // Nếu nó vẫn bị kẹt ở đây, có nghĩa là file _ViewImports.cshtml của bạn
                // đang bị thiếu hoặc sai, làm cho form không gửi dữ liệu lên.
                return View(model);
            }

            try
            {
                var inputUserName = model.UserName?.Trim();
                var inputPassword = model.Password?.Trim();

                // === BƯỚC 1: KIỂM TRA ADMIN ===
                var admin = await _context.AdminAccounts
                    .FirstOrDefaultAsync(a => a.AdminName.ToLower() == inputUserName.ToLower() && a.IsActive == true);

                if (admin != null)
                {
                    if (admin.Password != null && admin.Password.Trim() == inputPassword)
                    {
                        await SignInUser(admin.AdminID.ToString(), admin.AdminName, "Admin");
                        return RedirectToLocal(returnUrl);
                    }
                }

                // === BƯỚC 2: KIỂM TRA GIÁO VIÊN ===
                var teacher = await _context.Teachers
                    .FirstOrDefaultAsync(t => t.Phone == inputUserName && t.IsActive == true);

                if (teacher != null)
                {
                    if (teacher.Password != null && teacher.Password.Trim() == inputPassword)
                    {
                        await SignInUser(teacher.TeacherID.ToString(), teacher.FullName, "Teacher");
                      
                        return RedirectToLocal(returnUrl);
                    }
                }

                // === BƯỚC 3: NẾU CẢ 2 ĐỀU SAI ===
                ViewBag.Error = "Tên đăng nhập hoặc mật khẩu không đúng!";
                return View(model);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Đã xảy ra lỗi: " + ex.Message;
                return View(model);
            }
        }

        // Tách hàm Đăng nhập
        private async Task SignInUser(string userId, string userName, string role)
        {
            var claims = new List<Claim>
            {
                // Dòng quan trọng nhất đã được thêm vào:
                new Claim(ClaimTypes.NameIdentifier, userId), // ID (AdminID hoặc TeacherID)

                new Claim(ClaimTypes.Name, userName),        // Tên hiển thị
                new Claim(ClaimTypes.Role, role)             // Vai trò
                
                // (Bạn có thể thêm các Claim khác nếu cần, vd: Email)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = false // (Tùy chọn: false = đóng trình duyệt là logout)
                // ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30) // (Tùy chọn: Thời gian hết hạn)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
        }

        // Tách hàm Chuyển hướng
        private IActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            else
            {
                return RedirectToAction("Index", "Home", new { area = "Admin" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account", new { area = "Admin" });
        }
    }
}