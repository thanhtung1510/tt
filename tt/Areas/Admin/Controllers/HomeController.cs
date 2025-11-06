using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization; // Có thể cần thêm

namespace tt.Areas.Admin.Controllers
{
    [Area("Admin")]
    // 🌟 KẾ THỪA TỪ BASEADMINCONTROLLER
    public class HomeController : BaseAdminController
    {
        // 🌟 XÓA HẾT CODE KIỂM TRA SESSION
        public IActionResult Index()
        {
            // [Authorize] ở BaseAdminController đã lo việc bảo vệ.
            // Nếu code chạy được đến đây, có nghĩa là đã đăng nhập thành công.
            return View();
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}