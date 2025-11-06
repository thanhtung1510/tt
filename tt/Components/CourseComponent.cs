using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using tt.Models;

namespace tt.ViewComponents
{
    public class CourseComponent : ViewComponent
    {
        private readonly DataContext _context;

        public CourseComponent(DataContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke()
        {
            // Lấy danh sách khóa học từ SQL (bảng Courses)
            var courses = _context.Courses.ToList();

            // Truyền danh sách này xuống view (Default.cshtml)
            return View(courses);
        }
    }
}
