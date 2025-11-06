using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tt.Models;
using Microsoft.AspNetCore.Http; // <-- Thêm thư viện này
using System.Linq; // <-- Thêm thư viện này
using System.Threading.Tasks; // <-- Thêm thư viện này
using System; // <-- Thêm thư viện này

namespace tt.Controllers
{
    public class OrderController : Controller
    {
        private readonly DataContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor; // <-- Thêm dịch vụ Session

        // Sửa Constructor
        public OrderController(DataContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        // --- Hàm helper để lấy UserID từ Session ---
        private int? GetCurrentUserId()
        {
            return _httpContextAccessor.HttpContext.Session.GetInt32("UserID");
        }

        // =================================================================
        // ACTION 1: THANH TOÁN (LẤY TỪ DATABASE)
        // =================================================================
        [HttpGet] // Nên dùng Get cho hành động chuyển hướng đơn giản
        public async Task<IActionResult> Checkout()
        {
            // int userId = 1; // (Cũ)
            var userId = GetCurrentUserId(); // (Mới)

            if (userId == null)
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để thanh toán.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Cart") });
            }

            // Lấy giỏ hàng TỪ DATABASE
            var cart = await _context.Carts
                .Where(c => c.UserID == userId.Value)
                .Include(c => c.Book)
                .ToListAsync();

            if (!cart.Any())
                return RedirectToAction("Index", "Cart");

            // --- Kiểm tra tồn kho trước khi tạo đơn (Rất quan trọng) ---
            foreach (var item in cart)
            {
                if (item.Book.Stock < item.Quantity)
                {
                    TempData["ErrorMessage"] = $"Sách '{item.Book.NameBook}' không đủ số lượng (chỉ còn {item.Book.Stock}).";
                    return RedirectToAction("Index", "Cart");
                }
            }

            // Tạo Order
            var order = new Order
            {
                UserID = userId.Value, // (Mới)
                Total = cart.Sum(c => c.Book.Price * c.Quantity),
                OrderStatus = "Pending",
                CreatedAt = DateTime.Now
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync(); // Lưu để lấy OrderID

            // Tạo OrderDetail và trừ tồn kho
            foreach (var item in cart)
            {
                var orderDetail = new OrderDetail
                {
                    OrderID = order.OrderID,
                    BookID = item.BookID,
                    Quantity = item.Quantity,
                    Price = item.Book.Price
                };
                _context.OrderDetails.Add(orderDetail);

                // Trừ tồn kho
                item.Book.Stock -= item.Quantity;
                _context.Books.Update(item.Book);
            }

            _context.Carts.RemoveRange(cart); // Xóa giỏ hàng
            await _context.SaveChangesAsync(); // Lưu tất cả thay đổi

            TempData["SuccessMessage"] = "Đặt hàng thành công!";
            return RedirectToAction("History");
        }

        // =================================================================
        // ACTION 2: XEM LỊCH SỬ ĐƠN HÀNG
        // =================================================================
        [HttpGet]
        public async Task<IActionResult> History()
        {
            // int userId = 1; // (Cũ)
            var userId = GetCurrentUserId(); // (Mới)

            if (userId == null)
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để xem lịch sử.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("History", "Order") });
            }

            var orders = await _context.Orders
                .Where(o => o.UserID == userId.Value) // (Mới)
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Book)
                .OrderByDescending(o => o.CreatedAt) // Sắp xếp đơn mới nhất lên đầu
                .ToListAsync();

            return View(orders);
        }
    }
}