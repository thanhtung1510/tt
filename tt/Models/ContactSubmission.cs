using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    [Table("ContactSubmission")]
    public class ContactSubmission
    {
        [Key]
        public int ContactID { get; set; }

        // ID của người dùng nếu họ đã đăng nhập
        public int? UserID { get; set; }

        [ForeignKey("UserID")]
        public UserAccount? User { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(100)]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [StringLength(20)]
        public string Phone { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [StringLength(100)]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; }

        [StringLength(100)]
        public string? CourseInterest { get; set; } // Khóa học quan tâm

        [Required(ErrorMessage = "Vui lòng nhập tin nhắn")]
        public string Message { get; set; } // Tin nhắn

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public bool IsHandled { get; set; } = false; // Admin đã xử lý chưa
    }
}
