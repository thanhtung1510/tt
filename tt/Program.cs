using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using tt.Models; // Đảm bảo DataContext của bạn ở đây
using Microsoft.AspNetCore.Authentication.Cookies;
var builder = WebApplication.CreateBuilder(args);

// ======================================================
// 🔹 1. Cấu hình Database
// ======================================================

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// Chỉ đăng ký DataContext MỘT lần
builder.Services.AddDbContext<tt.Models.DataContext>(options =>
{
    options.UseSqlServer(connectionString);

    // Bật ghi log dữ liệu nhạy cảm (như tham số SQL) CHỈ khi ở môi trường Development
    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
    }
});

// GHI CHÚ: Đã xóa "ApplicationDbContext" vì bạn không dùng ASP.NET Identity
// GHI CHÚ: Đã xóa "IEmailSender" vì AccountController của bạn không dùng nó

// ======================================================
// 🔹 2. Cấu hình dịch vụ MVC + Session
// ======================================================

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();

// Thêm dịch vụ Bộ nhớ đệm (Cache) để Session hoạt động
builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ======================================================
// 🔹 3. Cấu hình xác thực Cookie (Authentication)
// ======================================================
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // ⛔️ SỬA LỖI QUAN TRỌNG:
        // Phải trỏ đường dẫn đến đúng Area "Admin" của bạn
        options.LoginPath = "/Admin/Account/Login";
        options.LogoutPath = "/Admin/Account/Logout";
        options.AccessDeniedPath = "/Admin/Home/AccessDenied"; // (Hoặc trang bạn muốn)

        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    });

// GHI CHÚ: Đã xóa lần đăng ký "AddDbContext<DataContext>" bị trùng lặp ở đây

// ======================================================
builder.Services.AddScoped<tt.Services.MomoService>();
// 🔹 4. Build app
// ======================================================
var app = builder.Build();

// ======================================================
// 🔹 5. Middleware Pipeline
// ======================================================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Thứ tự rất quan trọng:
app.UseSession();        // 1. Session
app.UseAuthentication(); // 2. Xác thực (kiểm tra cookie)
app.UseAuthorization();  // 3. Ủy quyền (kiểm tra [Authorize])

// ======================================================
// 🔹 6. Định tuyến MVC
// ======================================================
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

// ======================================================
// 🔹 7. Chạy ứng dụng
// ======================================================
app.Run();