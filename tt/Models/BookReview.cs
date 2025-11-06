using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    [Table("BookReview")]
    public class BookReview
    {
        [Key]
        public int ReviewID { get; set; }

        [Required]
        [ForeignKey("Book")]
        public int BookID { get; set; } // Khóa ngoại đến Book

        [Required]
        [ForeignKey("UserAccount")]
        public int UserID { get; set; } // Khóa ngoại đến UserAccount

        [Required]
        [Range(1, 5)] // Đảm bảo rating từ 1 đến 5
        public int Rating { get; set; } // Số sao đánh giá

        [StringLength(1000, ErrorMessage = "Bình luận không được vượt quá 1000 ký tự.")]
        public string Comment { get; set; } // Nội dung bình luận (có thể null nếu chỉ đánh giá sao)

        public DateTime CreatedAt { get; set; }

        // Navigation properties
        public virtual Book Book { get; set; }
        public virtual UserAccount User { get; set; }

        public BookReview()
        {
            CreatedAt = DateTime.Now; // Tự động gán ngày giờ khi tạo
        }
    }
}
