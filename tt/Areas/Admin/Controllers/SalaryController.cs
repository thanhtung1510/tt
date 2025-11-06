using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace tt.Areas.Admin.Controllers
{
    [Area("Admin")]
    // 🌟 CHỈ CHO PHÉP "NHÃN" ADMIN
    [Authorize(Roles = "Admin")]
    public class SalaryController : BaseAdminController
    {
        public IActionResult Index()
        {
            // Chỉ Admin mới vào được đây
            return View();
        }
    }
}