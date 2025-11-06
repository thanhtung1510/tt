using Microsoft.AspNetCore.Mvc;
using tt.Models;
using System.Linq;

namespace tt.Components
{
    public class BookComponent : ViewComponent
    {
        private readonly DataContext _context;

        public BookComponent(DataContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke()
        {
            // Lấy danh sách sách tiếng Trung từ DB
            var books = _context.Books.ToList();
            return View(books);
        }
    }
}
