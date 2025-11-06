using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    [Table("UserAccount")]
    public class UserAccount
    {
        [Key]
        public int UserID { get; set; }

        [Required]
        public string UserName { get; set; } = string.Empty;

        public string? Email { get; set; }
        public string? Phone { get; set; }

        [Required]
        public string Password { get; set; } = string.Empty;

        public bool IsVerified { get; set; } = false;

        public string? OtpCode { get; set; }
        public DateTime? OtpExpireTime { get; set; }
        // ... (các thuộc tính khác của bạn)

        // Liên kết đến các bảng "con"
        public virtual ICollection<Enrollment> Enrollments { get; set; }
        public virtual ICollection<TeacherReview> Reviews { get; set; }
    }
}

