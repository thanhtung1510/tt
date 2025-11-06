using Microsoft.AspNetCore.Mvc;
using System.Linq;
using tt.Models;

namespace tt.Components
{
    public class PostComponent : ViewComponent
    {
        private readonly DataContext _context;

        public PostComponent(DataContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke()
        {
            var posts = _context.Posts
                                .OrderByDescending(p => p.CreatedDate)
                                .Take(10)
                                .ToList();

            return View(posts);
        }
    }
}
