using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    [Table("PostComment")] // Tên bảng trong CSDL
    public class PostComment
    {
        [Key] // Khóa chính
        public int CommentID { get; set; }

        [Required]
        public int PostID { get; set; } // Khóa ngoại liên kết đến bảng Post

        [Required]
        public int UserID { get; set; } // Khóa ngoại liên kết đến bảng UserAccount

        [Required(ErrorMessage = "Nội dung bình luận không được để trống.")]
        [StringLength(1000, ErrorMessage = "Bình luận không được quá 1000 ký tự.")] // Giới hạn độ dài
        public string Content { get; set; } = string.Empty; // Nội dung bình luận

        public DateTime CreatedAt { get; set; } // Ngày giờ tạo bình luận

        // --- Navigation Properties (Để Entity Framework liên kết các bảng) ---
        [ForeignKey("PostID")]
        public virtual Post? Post { get; set; } // Liên kết đến bài viết

        [ForeignKey("UserID")]
        public virtual UserAccount? UserName { get; set; } // Liên kết đến người dùng đã bình luận
    }
}

