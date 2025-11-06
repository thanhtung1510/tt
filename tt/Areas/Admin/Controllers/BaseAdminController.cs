using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace tt.Areas.Admin.Controllers
{
    [Area("Admin")]
    // Yêu cầu phải đăng nhập, và Role phải là "Admin" HOẶC "Teacher"
    [Authorize(Roles = "Admin, Teacher")]
    public abstract class BaseAdminController : Controller
    {
        // Để trống
    }
}