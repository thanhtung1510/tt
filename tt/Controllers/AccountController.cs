using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore; // Cần cho async FirstOrDefaultAsync
using System.Net;
using System.Net.Mail;
// using tt.Data; // Đảm bảo using đúng namespace của DataContext
using tt.Models; // Namespace chứa DataContext, UserAccount, RegisterViewModel
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http; // Cần cho Session và IHttpContextAccessor

namespace tt.Controllers
{
    public class AccountController : Controller
    {
        // Sử dụng DataContext (đã sửa)
        private readonly DataContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AccountController(DataContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        // ==========================
        // 🔹 Đăng ký (GET)
        // ==========================
        [HttpGet]
        public IActionResult Register() => View();

        // ==========================
        // 🔹 Đăng ký (POST - Logic đã sửa để xử lý đăng ký lại)
        // ==========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model); // Trả về lỗi validation nếu có
            }

            // --- Sửa logic kiểm tra trùng ---
            var existingUser = await _context.UserAccounts
                .FirstOrDefaultAsync(u => u.UserName == model.UserName || u.Email == model.EmailOrPhone || u.Phone == model.EmailOrPhone);

            string otp = new Random().Next(100000, 999999).ToString();
            DateTime otpExpireTime = DateTime.Now.AddMinutes(5); // Thời gian OTP hết hạn (ví dụ 5 phút)

            UserAccount userToProcess;

            if (existingUser != null)
            {
                // --- Nếu user tồn tại ---
                if (existingUser.IsVerified)
                {
                    // Nếu đã xác thực -> báo lỗi trùng
                    if (existingUser.UserName == model.UserName)
                        ViewBag.Error = "Tên đăng nhập đã được sử dụng!";
                    else if (existingUser.Email == model.EmailOrPhone)
                        ViewBag.Error = "Email đã được sử dụng!";
                    else // if (existingUser.Phone == model.EmailOrPhone) // Phone cũng là duy nhất
                        ViewBag.Error = "Số điện thoại đã được sử dụng!";

                    return View(model); // Trả về form đăng ký với thông báo lỗi
                }
                else
                {
                    // Nếu chưa xác thực (tài khoản "ma") -> Cập nhật thông tin và gửi lại OTP
                    userToProcess = existingUser;
                    // Chỉ cập nhật mật khẩu nếu người dùng nhập mật khẩu mới
                    if (!string.IsNullOrEmpty(model.Password))
                    {
                        userToProcess.Password = model.Password; // Cập nhật mật khẩu mới (NÊN MÃ HÓA)
                    }
                    userToProcess.OtpCode = otp; // Tạo mã OTP mới
                    userToProcess.OtpExpireTime = otpExpireTime; // Cập nhật thời gian hết hạn
                                                                 // Cập nhật lại Email/Phone nếu người dùng thay đổi VÀ nó chưa bị dùng bởi user ĐÃ XÁC THỰC khác
                    if (model.EmailOrPhone.Contains("@"))
                    {
                        if (!_context.UserAccounts.Any(u => u.Email == model.EmailOrPhone && u.IsVerified && u.UserID != userToProcess.UserID))
                        {
                            userToProcess.Email = model.EmailOrPhone;
                            userToProcess.Phone = null; // Xóa phone nếu nhập email
                        }
                        else
                        {
                            ViewBag.Error = "Email này đã được sử dụng bởi một tài khoản đã xác thực khác.";
                            return View(model);
                        }
                    }
                    else
                    {
                        if (!_context.UserAccounts.Any(u => u.Phone == model.EmailOrPhone && u.IsVerified && u.UserID != userToProcess.UserID))
                        {   
                            userToProcess.Phone = model.EmailOrPhone;
                            userToProcess.Email = null; // Xóa email nếu nhập phone
                        }
                        else
                        {
                            ViewBag.Error = "Số điện thoại này đã được sử dụng bởi một tài khoản đã xác thực khác.";
                            return View(model);
                        }
                    }
                    // Cập nhật UserName nếu nó chưa bị dùng bởi user ĐÃ XÁC THỰC khác
                    if (!_context.UserAccounts.Any(u => u.UserName == model.UserName && u.IsVerified && u.UserID != userToProcess.UserID))
                    {
                        userToProcess.UserName = model.UserName;
                    }
                    else
                    {
                        ViewBag.Error = "Tên đăng nhập này đã được sử dụng bởi một tài khoản đã xác thực khác.";
                        return View(model);
                    }

                    _context.UserAccounts.Update(userToProcess); // Đánh dấu là cần cập nhật
                }
            }
            else
            {
                // --- Nếu user chưa tồn tại -> Tạo mới ---
                userToProcess = new UserAccount
                {
                    UserName = model.UserName,
                    Password = model.Password, // Nên mã hóa mật khẩu ở đây
                    IsVerified = false,
                    OtpCode = otp,
                    OtpExpireTime = otpExpireTime
                };

                if (model.EmailOrPhone.Contains("@"))
                    userToProcess.Email = model.EmailOrPhone;
                else
                    userToProcess.Phone = model.EmailOrPhone;

                _context.UserAccounts.Add(userToProcess); // Đánh dấu là cần thêm mới
            }

            try
            {
                await _context.SaveChangesAsync(); // Lưu thay đổi (thêm mới hoặc cập nhật)
            }
            catch (DbUpdateException ex)
            {
                // Bắt lỗi nếu có vi phạm ràng buộc duy nhất (ví dụ: trùng email/phone/username do race condition)
                // Ghi log lỗi và thông báo cho người dùng
                Console.WriteLine($"Lỗi lưu database khi đăng ký: {ex.InnerException?.Message ?? ex.Message}");
                ViewBag.Error = "Đã xảy ra lỗi khi lưu thông tin. Vui lòng thử lại.";
                return View(model);
            }


            // --- Gửi OTP ---
            string recipient = !string.IsNullOrEmpty(userToProcess.Email) ? userToProcess.Email : userToProcess.Phone;
            if (!string.IsNullOrEmpty(recipient))
            {
                try
                {
                    if (recipient.Contains("@"))
                        await SendEmailOtp(recipient, otp);
                    else
                        SendSmsOtp(recipient, otp); // Giả sử bạn có hàm SendSmsOtp
                }
                catch (Exception emailEx)
                {
                    Console.WriteLine($"Lỗi gửi OTP: {emailEx.Message}");
                    // Có thể không cần báo lỗi nghiêm trọng cho user, chỉ cần log lại
                    // ViewBag.Error = "Không thể gửi mã OTP. Vui lòng kiểm tra lại Email/SĐT.";
                    // return View(model); // Xem xét có nên chặn ở đây không
                }
            }
            else
            {
                // Xử lý trường hợp không có email hay phone (dù validation nên chặn)
                ViewBag.Error = "Không thể gửi OTP do thiếu thông tin liên lạc.";
                return View(model);
            }


            // Lưu UserId vào Session để dùng ở trang VerifyOtp
            _httpContextAccessor.HttpContext.Session.SetInt32("PendingUserId", userToProcess.UserID);

            return RedirectToAction("VerifyOtp"); // Chuyển đến trang nhập OTP
        }


        // ==========================
        // 🔹 Xác thực OTP (GET)
        // ==========================
        [HttpGet]
        public IActionResult VerifyOtp() => View();

        // ==========================
        // 🔹 Xác thực OTP (POST)
        // ==========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyOtp(string otp) // Hoặc List<string> otpDigits nếu dùng 6 ô
        {
            var userId = _httpContextAccessor.HttpContext.Session.GetInt32("PendingUserId");
            if (userId == null)
            {
                ViewBag.Error = "Phiên xác thực đã hết hạn hoặc không hợp lệ. Vui lòng đăng ký lại.";
                return View(); // Quay lại trang OTP với lỗi
            }

            // --- Xử lý nếu dùng 6 ô nhập OTP ---
            // string combinedOtp = otp; // Giả sử bạn đã gộp 6 ô thành 1 string tên 'otp' trong View
            // if (string.IsNullOrWhiteSpace(combinedOtp) || combinedOtp.Length != 6)
            // {
            //     ViewBag.Error = "Vui lòng nhập đủ 6 số OTP.";
            //     return View();
            // }
            // ---

            var user = await _context.UserAccounts.FirstOrDefaultAsync(u => u.UserID == userId.Value);

            // Kiểm tra user, mã OTP và thời gian hết hạn
            if (user != null && user.OtpCode == otp /* combinedOtp */ && user.OtpExpireTime >= DateTime.Now)
            {
                user.IsVerified = true;
                user.OtpCode = null; // Xóa OTP sau khi xác thực
                user.OtpExpireTime = null; // Xóa thời gian hết hạn
                _context.UserAccounts.Update(user);
                await _context.SaveChangesAsync();

                // Xóa session OTP sau khi xác thực thành công
                _httpContextAccessor.HttpContext.Session.Remove("PendingUserId");

                TempData["SuccessMessage"] = "🎉 Xác thực tài khoản thành công! Bạn có thể đăng nhập ngay.";
                return RedirectToAction("Login", "Account"); // Chuyển đến trang đăng nhập
            }
            else
            {
                // Thông báo lỗi cụ thể hơn
                if (user != null && user.OtpExpireTime < DateTime.Now)
                {
                    ViewBag.Error = "Mã OTP đã hết hạn. Vui lòng thử gửi lại mã.";
                    // Cân nhắc: Có thể cung cấp nút gửi lại OTP ở đây
                }
                else
                {
                    ViewBag.Error = "Mã OTP không đúng. Vui lòng kiểm tra lại.";
                }
                // Không xóa PendingUserId nếu sai OTP để user thử lại
                return View(); // Quay lại trang OTP với lỗi
            }
        }


        // ==========================
        // 🔹 Đăng nhập (GET - Xử lý returnUrl)
        // ==========================
        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl; // Truyền returnUrl vào ViewBag để dùng trong form
            return View();
        }

        // ==========================
        // 🔹 Đăng nhập (POST - Xử lý returnUrl)
        // ==========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Nhận 3 tham số từ form và returnUrl
        public async Task<IActionResult> Login(string username, string emailOrPhone, string password, string returnUrl = null)
        {
            UserAccount user = null;

            // --- Logic tìm User (ưu tiên username, sau đó đến email/phone) ---
            if (!string.IsNullOrEmpty(username))
            {
                user = await _context.UserAccounts.FirstOrDefaultAsync(u =>
                   u.UserName == username && u.Password == password && u.IsVerified);
            }

            if (user == null && !string.IsNullOrEmpty(emailOrPhone))
            {
                user = await _context.UserAccounts.FirstOrDefaultAsync(u =>
                   (u.Email == emailOrPhone || u.Phone == emailOrPhone)
                   && u.Password == password
                   && u.IsVerified);
            }
            // --- Kết thúc Logic tìm User ---

            if (user != null)
            {
                // Đăng nhập thành công, lưu thông tin vào Session
                _httpContextAccessor.HttpContext.Session.SetString("UserName", user.UserName);
                _httpContextAccessor.HttpContext.Session.SetInt32("UserID", user.UserID); // Lưu UserId với key là "UserID" (hoa)

                // --- Xử lý returnUrl ---
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    // Nếu có returnUrl hợp lệ, chuyển hướng về đó
                    return LocalRedirect(returnUrl);
                }
                else
                {
                    // Nếu không có returnUrl hoặc không hợp lệ, chuyển về trang chủ
                    return RedirectToAction("Index", "Home");
                }
                // --- Kết thúc xử lý returnUrl ---
            }
            else // Đăng nhập thất bại
            {
                ViewBag.Error = "Thông tin đăng nhập không đúng, hoặc tài khoản chưa được xác thực.";
                ViewBag.ReturnUrl = returnUrl; // Phải gửi lại ReturnUrl cho View
                                               // Trả về View với dữ liệu người dùng đã nhập (nếu muốn giữ lại)
                                               // Tạo một ViewModel tạm nếu cần để truyền lại username/emailOrPhone
                                               // var loginViewModel = new { UserName = username, EmailOrPhone = emailOrPhone };
                return View(); // Trả về View("Login", loginViewModel); nếu có ViewModel
            }
        }


        // ==========================
        // 🔹 Đăng xuất
        // ==========================
        public IActionResult Logout()
        {
            _httpContextAccessor.HttpContext.Session.Clear(); // Xóa toàn bộ Session
            return RedirectToAction("Index", "Home"); // Chuyển về trang chủ
        }

        // ==========================
        // 🔹 Gửi OTP qua Email (Không thay đổi)
        // ==========================
        private async Task SendEmailOtp(string email, string otp)
        {
            var fromAddress = new MailAddress("aulethanhtung72019@gmail.com", "Website Tiếng Trung ANLAOSHI");
            var toAddress = new MailAddress(email);
            const string fromPassword = "sqcaxjgqumctlyhn"; // App password Gmail

            const string subject = "Xác thực tài khoản của bạn";
            string body = $@"
                 <div style='font-family:Arial,sans-serif;padding:20px;border:1px solid #eee;border-radius:10px;max-width:500px;margin:auto;'>
                     <h2 style='color:#d32f2f;text-align:center;'>Mã xác thực đăng ký</h2>
                     <p>Xin chào,</p>
                     <p>Cảm ơn bạn đã đăng ký tại <strong>Website Tiếng Trung ANLAOSHI</strong>.</p>
                     <p style='font-size:18px;'>Mã OTP của bạn là:
                         <span style='font-weight:bold;color:#1976d2;'>{otp}</span>
                     </p>
                     <p style='font-size:14px;color:#555;'>Mã này sẽ hết hạn sau <strong>5 phút</strong>.</p>
                     <hr />
                     <p style='font-size:12px;color:#999;text-align:center;'>Vui lòng không chia sẻ mã này với bất kỳ ai.</p>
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

            try
            {
                await smtp.SendMailAsync(message);
            }
            catch (Exception ex)
            {
                // Ghi log lỗi gửi mail nếu cần
                Console.WriteLine($"Lỗi gửi mail OTP: {ex.Message}");
                // Xem xét ném lại lỗi hoặc xử lý khác nếu việc gửi mail là bắt buộc
                // throw;
            }
        }

        // ==========================
        // 🔹 Gửi OTP qua SMS (demo - Không thay đổi)
        // ==========================
        private void SendSmsOtp(string phone, string otp)
        {
            Console.WriteLine($"[Demo] Gửi OTP {otp} tới số {phone}");
            // Trong thực tế, bạn sẽ tích hợp API của nhà cung cấp SMS tại đây
        }
        // (Hãy chắc chắn bạn đã có 'using Microsoft.EntityFrameworkCore;' 
        // và 'using System.Linq;' ở đầu file AccountController.cs nhé)

        // =================================================================
        // ACTION: HIỂN THỊ TRANG LỊCH HỌC CỦA TÔI (ĐÃ SỬA LỖI)
        // =================================================================
        [HttpGet]
        public async Task<IActionResult> MySchedule()
        {
            // --- BƯỚC 1: KIỂM TRA ĐĂNG NHẬP ---
            var userId = _httpContextAccessor.HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để xem lịch học.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("MySchedule", "Account") });
            }

            // --- BƯỚC 2: TRUY VẤN CƠ SỞ DỮ LIỆU (PHIÊN BẢN HIỆU QUẢ) ---

            // Lấy tất cả các buổi học (Schedules) đã bao gồm thông tin Lớp và Khóa học,
            // lọc theo các lớp mà người dùng đã đăng ký và thanh toán.
            var myScheduleList = await _context.Schedules
                .Include(s => s.CourseDetail)       // Lấy thông tin Lớp học (CourseDetail)
                    .ThenInclude(cd => cd.Course)   // Từ Lớp học, lấy thông tin Khóa học (Course)
                .Where(s =>
                    // Điều kiện lọc: Buổi học này (s) phải thuộc một lớp (CourseDetailID)
                    // mà có tồn tại (Any) một đơn đăng ký (Enrollment)
                    // thỏa mãn cả 3 điều kiện:
                    _context.Enrollment.Any(e =>
                        e.CourseDetailID == s.CourseDetailID && // 1. Khớp với lớp
                        e.UserID == userId.Value &&           // 2. Của user này
                        e.PaymentStatus == 1                  // 3. Đã thanh toán
                    )
                )
                .OrderBy(s => s.SessionStartTime) // Sắp xếp lịch theo thời gian sớm nhất
                .ToListAsync();

            // --- BƯỚC 3: TRẢ VỀ VIEW ---
            // Gửi danh sách lịch học (List<Schedule>) này sang View "MySchedule"
            return View(myScheduleList);
        }
    }
}

