using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore; // Cần thiết cho Include và ThenInclude
using tt.Models; // Hoặc tt.Data nếu DataContext ở đó
using Microsoft.AspNetCore.Http; // Cần thiết cho IHttpContextAccessor và Session
using System; // Cần thiết cho DateTime
using System.Linq; // Cần thiết cho OrderByDescending
using System.Threading.Tasks; // Cần thiết cho async/await

namespace tt.Controllers
{
    public class PostController : Controller
    {
        private readonly DataContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor; // Để đọc Session

        // Constructor để inject DbContext và HttpContextAccessor
        public PostController(DataContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        // GET: /Post/Details/5
        [HttpGet] // Chỉ định đây là action GET
        public async Task<IActionResult> Details(int id)
        {
            // Truy vấn bài viết dựa vào ID
            // Đồng thời nạp (Include) danh sách Comments liên quan
            // Và nạp (ThenInclude) thông tin User của mỗi Comment
            var post = await _context.Posts
                                .Include(p => p.Comments) // Nạp danh sách bình luận
                                    .ThenInclude(c => c.UserName) // Từ mỗi bình luận, nạp thông tin người dùng
                                .FirstOrDefaultAsync(p => p.PostID == id); // Tìm bài viết theo ID

            // Nếu không tìm thấy bài viết, trả về trang lỗi 404 Not Found
            if (post == null)
            {
                return NotFound();
            }

            // Nếu tìm thấy, truyền đối tượng post vào View "Details.cshtml"
            // View này sẽ tự động được tìm trong /Views/Post/Details.cshtml
            return View(post);
        }

        // POST: /Post/AddComment
        [HttpPost] // Chỉ định đây là action POST (xử lý khi form được gửi đi)
        [ValidateAntiForgeryToken] // Bảo mật chống tấn công CSRF
        public async Task<IActionResult> AddComment(int postId, string commentContent)
        {
            // Lấy UserId của người dùng đang đăng nhập từ Session
            var userId = _httpContextAccessor.HttpContext.Session.GetInt32("UserID");

            // Kiểm tra xem người dùng đã đăng nhập chưa
            if (userId == null)
            {
                // Nếu chưa đăng nhập, lưu thông báo lỗi vào TempData
                TempData["CommentError"] = "Bạn cần đăng nhập để gửi bình luận.";
                // Chuyển hướng người dùng đến trang Login
                // Thêm returnUrl để sau khi đăng nhập thành công, họ quay lại đúng bài viết này
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Details", "Post", new { id = postId }) });
            }

            // Kiểm tra xem nội dung bình luận có bị trống không
            if (string.IsNullOrWhiteSpace(commentContent))
            {
                TempData["CommentError"] = "Nội dung bình luận không được để trống.";
                // Quay lại trang chi tiết bài viết (mà không lưu bình luận)
                return RedirectToAction("Details", new { id = postId });
            }
            // Kiểm tra độ dài tối đa (khớp với model PostComment)
            if (commentContent.Length > 1000)
            {
                TempData["CommentError"] = "Bình luận không được vượt quá 1000 ký tự.";
                return RedirectToAction("Details", new { id = postId });
            }


            // Tạo một đối tượng PostComment mới
            var comment = new PostComment
            {
                PostID = postId,       // ID của bài viết đang xem
                UserID = userId.Value, // ID của người dùng đã đăng nhập
                Content = commentContent.Trim(), // Nội dung bình luận (cắt khoảng trắng thừa)
                CreatedAt = DateTime.Now // Thời gian hiện tại
            };

            // Thêm bình luận mới vào DbContext
            _context.PostComments.Add(comment);
            // Lưu các thay đổi vào cơ sở dữ liệu
            await _context.SaveChangesAsync();

            // Lưu thông báo thành công vào TempData (sẽ hiển thị ở trang Details sau khi redirect)
            TempData["CommentSuccess"] = "Bình luận của bạn đã được gửi thành công!";
            // Chuyển hướng người dùng quay lại trang chi tiết bài viết
            return RedirectToAction("Details", new { id = postId });
        }
    }
}
