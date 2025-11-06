using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tt.Models;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace tt.Controllers
{
    public class BookController : Controller
    {
        private readonly DataContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public BookController(DataContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        // =================================================================
        // ACTION: INDEX (DANH SÁCH SÁCH) - ĐÃ CẬP NHẬT TÌM KIẾM
        // =================================================================
        [HttpGet] // Thêm [HttpGet] để rõ ràng
        public async Task<IActionResult> Index(string searchString)
        {
            // 1. Bắt đầu một truy vấn (chưa thực thi)
            var booksQuery = _context.Books.AsQueryable();

            // 2. Chỉ lọc nếu searchString có nội dung
            if (!String.IsNullOrEmpty(searchString))
            {
                // Dùng ToLower() để tìm kiếm không phân biệt hoa/thường
                string searchLower = searchString.ToLower();
                booksQuery = booksQuery.Where(b => b.NameBook.ToLower().Contains(searchLower));
            }

            // 3. Lưu lại từ khóa tìm kiếm để hiển thị lại trên View
            ViewData["CurrentFilter"] = searchString;

            // 4. Thực thi truy vấn (gọi database) và gửi kết quả về View
            var books = await booksQuery.ToListAsync();

            return View(books); // Trả về Views/Book/Index.cshtml
        }

        // =================================================================
        // ACTION: DETAIL (CHI TIẾT SÁCH)
        // =================================================================
        [HttpGet]
        public async Task<IActionResult> Detail(int id)
        {
            var book = await _context.Books
                                     .Include(b => b.Reviews)
                                         .ThenInclude(r => r.User)
                                     .FirstOrDefaultAsync(b => b.BookID == id);

            if (book == null)
            {
                return NotFound(); // Không tìm thấy sách
            }

            return View(book); // Trả về Views/Book/Detail.cshtml
        }

        // =================================================================
        // ACTION: ADDREVIEW (THÊM ĐÁNH GIÁ)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(int bookId, int rating, string comment)
        {
            var userId = _httpContextAccessor.HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                TempData["ReviewError"] = "Bạn cần đăng nhập để đánh giá.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Detail", "Book", new { id = bookId }) });
            }

            if (rating < 1 || rating > 5)
            {
                TempData["ReviewError"] = "Vui lòng chọn số sao đánh giá hợp lệ (1-5).";
                return RedirectToAction("Detail", new { id = bookId });
            }

            if (!string.IsNullOrEmpty(comment) && comment.Length > 1000)
            {
                TempData["ReviewError"] = "Bình luận không được vượt quá 1000 ký tự.";
                return RedirectToAction("Detail", new { id = bookId });
            }

            bool alreadyReviewed = await _context.BookReviews
                                         .AnyAsync(r => r.BookID == bookId && r.UserID == userId.Value);

            if (alreadyReviewed)
            {
                TempData["ReviewError"] = "Bạn đã đánh giá sách này rồi.";
                return RedirectToAction("Detail", new { id = bookId });
            }
            else
            {
                var review = new BookReview
                {
                    BookID = bookId,
                    UserID = userId.Value,
                    Rating = rating,
                    Comment = comment?.Trim(),
                    CreatedAt = DateTime.Now
                };

                _context.BookReviews.Add(review);
            }

            await _context.SaveChangesAsync();

            TempData["ReviewSuccess"] = "Cảm ơn bạn đã gửi đánh giá!";
            return RedirectToAction("Detail", new { id = bookId });
        }
    }
}