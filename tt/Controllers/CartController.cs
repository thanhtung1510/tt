using Microsoft.AspNetCore.Mvc;
using tt.Models;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http; // <-- Thêm thư viện này
using System.Threading.Tasks; // <-- Thêm thư viện này

namespace tt.Controllers
{
    public class CartController : Controller
    {
        private readonly DataContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor; // <-- Thêm dịch vụ Session

        // Sửa Constructor để nhận IHttpContextAccessor
        public CartController(DataContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        // --- Hàm helper để lấy UserID từ Session ---
        private int? GetCurrentUserId()
        {
            // Chúng ta sẽ giả định UserID được lưu trong Session sau khi đăng nhập
            // Ví dụ: _httpContextAccessor.HttpContext.Session.SetInt32("UserID", user.UserID);
            return _httpContextAccessor.HttpContext.Session.GetInt32("UserID");
        }

        // =================================================================
        // ACTION 1: HIỂN THỊ GIỎ HÀNG TỪ DATABASE
        // =================================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                // Nếu chưa đăng nhập, chuyển đến trang đăng nhập
                // (Bạn cần tạo trang Login trong AccountController)
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để xem giỏ hàng.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Cart") });
            }

            // Lấy các mục trong giỏ hàng TỪ DATABASE của user này
            var cartItems = await _context.Carts
                .Where(c => c.UserID == userId.Value)
                .Include(c => c.Book) // Lấy thông tin Sách
                .ToListAsync();

            return View(cartItems); // Gửi danh sách cartItems (từ DB) sang View
        }

        // =================================================================
        // ACTION 2: THÊM SÁCH VÀO GIỎ (LƯU VÀO DATABASE)
        // id ở đây là BookID
        // =================================================================
        [HttpGet]
        public async Task<IActionResult> AddToCart(int id, int quantity = 1) // id là BookID
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để thêm vào giỏ hàng.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Detail", "Book", new { id = id }) });
            }

            if (quantity <= 0) quantity = 1;

            try
            {
                var book = await _context.Books.FindAsync(id);
                if (book == null) return NotFound("Không tìm thấy sách.");

                // Kiểm tra tồn kho
                if (book.Stock < quantity)
                {
                    TempData["ErrorMessage"] = $"Số lượng tồn kho không đủ (chỉ còn {book.Stock}).";
                    return RedirectToAction("Detail", "Book", new { id = id });
                }

                // Kiểm tra xem sách này đã có trong giỏ của user chưa
                var cartItem = await _context.Carts
                    .FirstOrDefaultAsync(c => c.BookID == id && c.UserID == userId.Value);

                if (cartItem != null)
                {
                    // Nếu CÓ, chỉ cập nhật số lượng
                    int newQuantity = cartItem.Quantity + quantity;
                    if (book.Stock < newQuantity)
                    {
                        TempData["ErrorMessage"] = $"Số lượng trong giỏ vượt quá tồn kho (chỉ còn {book.Stock}).";
                        return RedirectToAction("Detail", "Book", new { id = id });
                    }
                    cartItem.Quantity = newQuantity;
                    _context.Update(cartItem);
                }
                else
                {
                    // Nếu CHƯA, tạo mới một Cart item
                    cartItem = new Cart
                    {
                        UserID = userId.Value,
                        BookID = id,
                        Quantity = quantity
                    };
                    _context.Carts.Add(cartItem);
                }

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Đã thêm sách vào giỏ hàng!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Đã xảy ra lỗi: " + ex.Message;
            }

            // Quay lại trang chi tiết sách
            return RedirectToAction("Detail", "Book", new { id = id });
        }

        // =================================================================
        // ACTION 3: XÓA SÁCH KHỎI GIỎ (XÓA TỪ DATABASE)
        // id ở đây là CartID (KHÔNG phải BookID)
        // =================================================================
        [HttpGet]
        public async Task<IActionResult> RemoveFromCart(int id) // id là CartID
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            // Tìm mục trong giỏ hàng (CartID) của user này
            var cartItem = await _context.Carts
                .FirstOrDefaultAsync(c => c.CartID == id && c.UserID == userId.Value);

            if (cartItem != null)
            {
                _context.Carts.Remove(cartItem);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Đã xóa sách khỏi giỏ hàng.";
            }

            return RedirectToAction("Index"); // Tải lại trang giỏ hàng
        }
    }
}