using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;        // Cần cho async operations và Include/ThenInclude
using System.Diagnostics;                 // Cần cho ErrorViewModel (nếu dùng)
using System.Net;                         // Cần cho MailAddress, NetworkCredential
using System.Net.Mail;                    // Cần cho MailMessage, SmtpClient
using tt.Models;                        // Namespace chứa DataContext và các Models (Post, ContactSubmission, UserAccount, Course...)
using Microsoft.Extensions.Logging;       // Cần cho ILogger
using Microsoft.AspNetCore.Http;          // Cần cho Session và IHttpContextAccessor
using System;                             // Cần cho DateTime
using System.Linq;                        // Cần cho LINQ operations như Select, OrderByDescending
using System.Threading.Tasks;             // Cần cho async/await
using System.Collections.Generic;         // Cần cho List<string>

namespace tt.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly DataContext _context; // Sử dụng DataContext
        private readonly IHttpContextAccessor _httpContextAccessor; // Để đọc Session

        // Constructor inject dependencies
        public HomeController(ILogger<HomeController> logger, DataContext context, IHttpContextAccessor httpContextAccessor)
        {
            _logger = logger;
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        // --- Action Index (Hiển thị trang chủ) ---
        public async Task<IActionResult> Index()
        {
            try
            {
                // Lấy danh sách bài viết (ví dụ: 10 bài mới nhất, chỉ active)
                var posts = await _context.Posts
                                    .Where(p => p.IsActive == true)
                                    .OrderByDescending(p => p.CreatedDate)
                                    .Take(10)
                                    .ToListAsync();

                // Lấy danh sách tên khóa học cho dropdown liên hệ
                var courseNames = await _context.Courses
                                           .OrderBy(c => c.CourseName)
                                           .Select(c => c.CourseName)
                                           .Distinct() // Lấy tên duy nhất
                                           .ToListAsync();
                ViewBag.CourseNames = courseNames ?? new List<string>(); // Đảm bảo không null

                // Lấy thông tin User (nếu đã đăng nhập) để tự động điền form liên hệ
                var userID = _httpContextAccessor.HttpContext.Session.GetInt32("UserID"); // Nhất quán key "UserID"
                UserAccount currentUser = null;
                if (userID != null)
                {
                    // Dùng FindAsync vì có await trong action Index
                    currentUser = await _context.UserAccounts.FindAsync(userID.Value);
                }
                ViewBag.CurrentUser = currentUser; // Truyền user qua ViewBag để Index.cshtml dùng

                // Truyền danh sách bài viết vào View làm Model chính
                return View(posts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi tải trang chủ (Index).");
                // Có thể trả về một View lỗi thân thiện hơn
                TempData["ErrorMessage"] = "Không thể tải trang chủ. Vui lòng thử lại sau.";
                return View(new List<Post>()); // Trả về view với danh sách rỗng
            }
        }

        // --- Action Details (Hiển thị chi tiết bài viết) ---
        // LƯU Ý: Action này nên được chuyển sang PostController nếu bạn đã tạo PostController
        // Nếu vẫn để ở đây, link "Đọc thêm" phải trỏ về Home/Details
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var post = await _context.Posts
                                     .Include(p => p.Comments) // Include comments
                                         .ThenInclude(c => c.UserName) // Include user cho từng comment
                                     .FirstOrDefaultAsync(p => p.PostID == id); // Tìm bài viết

                if (post == null)
                {
                    _logger.LogWarning($"Không tìm thấy bài viết với ID: {id}");
                    return NotFound($"Không tìm thấy bài viết ID={id}"); // Trả về 404
                }

                // Sắp xếp comment trước khi gửi sang View (tùy chọn)
                post.Comments = post.Comments?.OrderByDescending(c => c.CreatedAt).ToList() ?? new List<PostComment>();

                return View(post); // Trả về Views/Home/Details.cshtml
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi tải chi tiết bài viết ID: {id}.");
                TempData["ErrorMessage"] = "Không thể tải chi tiết bài viết. Vui lòng thử lại sau.";
                return RedirectToAction(nameof(Index)); // Chuyển về trang chủ
            }
        }


        // --- Action SubmitContact (Xử lý form liên hệ từ trang chủ) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitContact(ContactSubmission model) // Nhận model từ form
        {
            // Ưu tiên lấy UserID từ Session nếu người dùng đang đăng nhập
            var sessionUserId = _httpContextAccessor.HttpContext.Session.GetInt32("UserID"); // Nhất quán key "UserID"
            if (sessionUserId != null)
            {
                // Kiểm tra xem UserID từ form (nếu có) có khớp với Session không
                // Nếu không khớp hoặc form không có UserID -> Ghi đè bằng UserID từ Session
                if (model.UserID == null || model.UserID != sessionUserId.Value)
                {
                    _logger.LogWarning($"UserID trong form ({model.UserID}) khác với Session ({sessionUserId.Value}). Sử dụng UserID từ Session.");
                    model.UserID = sessionUserId;
                }
            }
            else // Nếu không có UserID trong Session
            {
                // Đảm bảo UserId trong model cũng là null (người lạ gửi)
                model.UserID = null;
            }

            // Kiểm tra ModelState sau khi đã xử lý UserId
            if (ModelState.IsValid)
            {
                model.CreatedAt = DateTime.Now;
                model.IsHandled = false; // Mặc định là chưa xử lý

                _context.ContactSubmissions.Add(model);

                try
                {
                    await _context.SaveChangesAsync(); // Lưu vào CSDL
                    _logger.LogInformation($"Đã lưu liên hệ mới từ {model.FullName} (ID: {model.ContactID}).");

                    // Gửi email thông báo cho Admin
                    await SendContactNotificationEmail(model);

                    TempData["SuccessMessage"] = "Thông tin liên hệ của bạn đã được gửi thành công! Chúng tôi sẽ liên lạc lại sớm.";
                }
                catch (DbUpdateException dbEx) // Bắt lỗi cụ thể từ CSDL
                {
                    _logger.LogError(dbEx, $"Lỗi CSDL khi lưu Contact Submission từ {model.FullName}: {dbEx.InnerException?.Message ?? dbEx.Message}");
                    TempData["ErrorMessage"] = "Đã xảy ra lỗi khi lưu thông tin vào cơ sở dữ liệu. Vui lòng thử lại.";
                }
                catch (SmtpException smtpEx) // Bắt lỗi cụ thể khi gửi mail
                {
                    _logger.LogError(smtpEx, $"Lỗi SMTP khi gửi email thông báo liên hệ của {model.FullName}.");
                    // Vẫn báo thành công cho user vì đã lưu CSDL, nhưng admin cần check log mail
                    TempData["SuccessMessage"] = "Thông tin của bạn đã được gửi. (Lưu ý: Có lỗi xảy ra khi gửi email thông báo).";
                }
                catch (Exception ex) // Bắt các lỗi chung khác
                {
                    _logger.LogError(ex, $"Lỗi không xác định khi xử lý Contact Submission từ {model.FullName}.");
                    TempData["ErrorMessage"] = "Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.";
                }
            }
            else // Nếu ModelState không hợp lệ
            {
                // Lấy lỗi đầu tiên để hiển thị (có thể cải thiện để hiển thị nhiều lỗi)
                var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault();
                TempData["ErrorMessage"] = firstError?.ErrorMessage ?? "Dữ liệu bạn nhập không hợp lệ. Vui lòng kiểm tra lại các trường.";
                _logger.LogWarning($"ModelState không hợp lệ khi SubmitContact từ {model.FullName}. Lỗi đầu tiên: {firstError?.ErrorMessage}");
                // Không cần trả về View("Index",...) vì Redirect sẽ hiển thị lỗi tốt hơn trên trang chủ
            }

            // Luôn quay lại trang chủ, phần #contact sẽ giúp cuộn xuống (nếu trình duyệt hỗ trợ)
            // Fragment (#contact) nên được xử lý bằng JavaScript ở Client-side nếu RedirectToAction không hỗ trợ trực tiếp
            // return Redirect(Url.Action("Index", "Home") + "#contact"); // Cách khác để thêm fragment
            return RedirectToAction("Index"); // Giữ đơn giản, TempData sẽ hiển thị thông báo
        }


        // --- Hàm gửi Email cho Admin ---
        private async Task SendContactNotificationEmail(ContactSubmission contact)
        {
            // --- Cấu hình thông tin người gửi và người nhận ---
            var fromAddress = new MailAddress("aulethanhtung72019@gmail.com", "Website Tiếng Trung ANLAOSHI"); // Email gửi đi
            var toAddress = new MailAddress("aulethanhtung72019@gmail.com"); // Email Admin nhận thông báo
            const string fromPassword = "sqcaxjgqumctlyhn"; // Mật khẩu ứng dụng Gmail của email gửi
            // ---

            string subject = $"Liên hệ mới từ Website: {contact.FullName}";
            // Cải thiện nội dung email, thêm liên kết User nếu có
            string userInfo = contact.UserID.HasValue
                ? $"Người dùng đã đăng nhập (UserID: {contact.UserID.Value})"
                : "Khách vãng lai";

            string body = $@"
                 <div style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
                     <h2 style='color: #DC2626; border-bottom: 1px solid #eee; padding-bottom: 10px;'>Thông Báo Liên Hệ Mới</h2>
                     <p>Bạn vừa nhận được một liên hệ mới từ website:</p>
                     <table style='width: 100%; border-collapse: collapse; margin: 15px 0;'>
                         <tr style='border-bottom: 1px solid #eee;'><td style='padding: 8px 0; font-weight: bold; width: 150px;'>Họ tên:</td><td>{WebUtility.HtmlEncode(contact.FullName)}</td></tr>
                         <tr style='border-bottom: 1px solid #eee;'><td style='padding: 8px 0; font-weight: bold;'>Số điện thoại:</td><td>{WebUtility.HtmlEncode(contact.Phone)}</td></tr>
                         <tr style='border-bottom: 1px solid #eee;'><td style='padding: 8px 0; font-weight: bold;'>Email:</td><td>{WebUtility.HtmlEncode(contact.Email)}</td></tr>
                         <tr style='border-bottom: 1px solid #eee;'><td style='padding: 8px 0; font-weight: bold;'>Khóa học QT:</td><td>{(string.IsNullOrEmpty(contact.CourseInterest) ? "(Không chọn)" : WebUtility.HtmlEncode(contact.CourseInterest))}</td></tr>
                         <tr style='border-bottom: 1px solid #eee;'><td style='padding: 8px 0; font-weight: bold;'>Người gửi:</td><td>{userInfo}</td></tr>
                         <tr style='border-bottom: 1px solid #eee;'><td style='padding: 8px 0; font-weight: bold;'>Thời gian:</td><td>{contact.CreatedAt:dd/MM/yyyy HH:mm:ss}</td></tr>
                     </table>
                     <p><strong>Nội dung tin nhắn:</strong></p>
                     <div style='background-color: #f9f9f9; border: 1px solid #eee; padding: 15px; border-radius: 4px; white-space: pre-wrap; word-wrap: break-word;'>{WebUtility.HtmlEncode(contact.Message)}</div>
                     <p style='margin-top: 25px; font-size: 0.9em; color: #777;'>
                         <i>Vui lòng đăng nhập vào hệ thống quản trị để xem chi tiết và đánh dấu đã xử lý.</i>
                     </p>
                 </div>";

            using var smtp = new SmtpClient
            {
                Host = "smtp.gmail.com",
                Port = 587,
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(fromAddress.Address, fromPassword)
            };

            using var message = new MailMessage(fromAddress, toAddress)
            {
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };

            // Không cần try-catch ở đây nữa vì đã bắt ở SubmitContact
            await smtp.SendMailAsync(message);
            _logger.LogInformation($"Gửi email thông báo liên hệ của '{contact.FullName}' thành công.");
        }

        // --- Action Privacy (Mặc định) ---
        public IActionResult Privacy()
        {
            return View();
        }

        // --- Action Error (Mặc định) ---
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            // return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
            // Hoặc đơn giản nếu không dùng ErrorViewModel
            _logger.LogError($"Truy cập trang lỗi. TraceId: {HttpContext.TraceIdentifier}");
            return View();
        }
    }
}

