using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tt.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting; // ⭐ Thêm để lấy đường dẫn wwwroot
using System.IO;                  // ⭐ Thêm để làm việc với file
using System;                     // ⭐ Thêm để dùng Guid

namespace tt.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class PostController : BaseAdminController
    {
        private readonly DataContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment; // ⭐ Inject dịch vụ môi trường web

        // ⭐ Cập nhật Constructor
        public PostController(DataContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment; // ⭐ Lưu lại webHostEnvironment
        }

        // GET: /Admin/Post
        public async Task<IActionResult> Index()
        {
            var posts = await _context.Posts
                                      .OrderByDescending(p => p.CreatedDate)
                                      .ToListAsync();
            return View(posts);
        }

        // GET: /Admin/Post/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var post = await _context.Posts.FirstOrDefaultAsync(m => m.PostID == id);
            if (post == null) return NotFound();
            return View(post);
        }

        // GET: /Admin/Post/Create
        public IActionResult Create()
        {
            // Gán giá trị mặc định nếu cần (hoặc làm trong view bằng input hidden)
            // var model = new Post { Category = 1, Status = 1 };
            // return View(model);
            return View();
        }

        // POST: /Admin/Post/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        // ⭐ Thêm tham số IFormFile imageFile
        public async Task<IActionResult> Create([Bind("Title,Abstract,Contents,Link,Author,IsActive,PostOrder,MenuID")] Post post, IFormFile? imageFile)
        // Bỏ Images, Category, Status khỏi Bind vì ta sẽ xử lý riêng
        {
            // Gán giá trị mặc định
            post.Category = 1;
            post.Status = 1;

            if (ModelState.IsValid)
            {
                post.CreatedDate = DateTime.Now;

                // ⭐ Xử lý file ảnh tải lên
                if (imageFile != null && imageFile.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "posts");
                    // Tạo thư mục nếu chưa có
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    // Tạo tên file duy nhất để tránh trùng lặp
                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(imageFile.FileName);
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    // Lưu file ảnh vào thư mục
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await imageFile.CopyToAsync(fileStream);
                    }
                    // Lưu đường dẫn tương đối vào database (quan trọng là có dấu / ở đầu)
                    post.Images = "/images/posts/" + uniqueFileName;
                }
                else
                {
                    post.Images = null; // Hoặc một ảnh mặc định nếu không tải lên
                }

                _context.Add(post);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Thêm bài viết thành công!";
                return RedirectToAction(nameof(Index));
            }
            // Nếu có lỗi validation, quay lại view Create
            return View(post);
        }


        // GET: /Admin/Post/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var post = await _context.Posts.FindAsync(id);
            if (post == null) return NotFound();
            return View(post);
        }

        // POST: /Admin/Post/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        // ⭐ Thêm tham số IFormFile imageFile
        public async Task<IActionResult> Edit(int id, [Bind("PostID,Title,Abstract,Contents,Images,Link,Author,CreatedDate,IsActive,PostOrder,MenuID")] Post post, IFormFile? imageFile)
        // Bỏ Category, Status khỏi Bind
        {
            if (id != post.PostID) return NotFound();

            // Gán giá trị mặc định (hoặc đảm bảo chúng không bị thay đổi)
            post.Category = 1;
            post.Status = 1;


            // Lấy entity gốc từ database để tránh lỗi tracking và cập nhật đúng
            var postInDb = await _context.Posts.AsNoTracking().FirstOrDefaultAsync(p => p.PostID == id);
            if (postInDb == null) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // ⭐ Xử lý file ảnh tải lên (nếu có)
                    if (imageFile != null && imageFile.Length > 0)
                    {
                        string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "posts");
                        if (!Directory.Exists(uploadsFolder))
                        {
                            Directory.CreateDirectory(uploadsFolder);
                        }
                        string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(imageFile.FileName);
                        string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        // (Tùy chọn) Xóa file ảnh cũ nếu tồn tại
                        if (!string.IsNullOrEmpty(postInDb.Images)) // Dùng ảnh từ DbContext gốc
                        {
                            string oldFilePath = Path.Combine(_webHostEnvironment.WebRootPath, postInDb.Images.TrimStart('/'));
                            if (System.IO.File.Exists(oldFilePath))
                            {
                                System.IO.File.Delete(oldFilePath);
                            }
                        }

                        // Lưu file mới
                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await imageFile.CopyToAsync(fileStream);
                        }
                        // Cập nhật đường dẫn ảnh mới
                        post.Images = "/images/posts/" + uniqueFileName;
                    }
                    else
                    {
                        // Nếu không tải file mới, giữ nguyên đường dẫn ảnh cũ từ database
                        post.Images = postInDb.Images;
                    }


                    // Cập nhật các trường khác (trừ khóa chính và ngày tạo)
                    _context.Entry(post).State = EntityState.Modified; // Báo cho EF Core biết là entity này đã được sửa
                    _context.Entry(post).Property(x => x.CreatedDate).IsModified = false; // Không cho sửa ngày tạo


                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Cập nhật bài viết thành công!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PostExists(post.PostID)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            // Nếu có lỗi validation, quay lại view Edit
            return View(post);
        }


        // GET: /Admin/Post/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var post = await _context.Posts.FirstOrDefaultAsync(m => m.PostID == id);
            if (post == null) return NotFound();
            return View(post);
        }

        // POST: /Admin/Post/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var post = await _context.Posts.FindAsync(id);
            if (post != null)
            {
                // (Tùy chọn) Xóa file ảnh liên quan trước khi xóa bài viết
                if (!string.IsNullOrEmpty(post.Images))
                {
                    string filePath = Path.Combine(_webHostEnvironment.WebRootPath, post.Images.TrimStart('/'));
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }
                _context.Posts.Remove(post);
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Xóa bài viết thành công!";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Post/Published
        public async Task<IActionResult> Published()
        {
            var publishedPosts = await _context.Posts
                                              .Where(p => p.IsActive == true)
                                              .OrderByDescending(p => p.CreatedDate)
                                              .ToListAsync();
            return View(publishedPosts); // Sử dụng Published.cshtml
        }


        private bool PostExists(int id)
        {
            return _context.Posts.Any(e => e.PostID == id);
        }
    }
}