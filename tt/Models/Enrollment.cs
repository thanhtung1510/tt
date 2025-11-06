using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

// Bọc toàn bộ lớp của bạn trong namespace tt.Models
namespace tt.Models
{
    // Thêm [Table] là một thói quen tốt để
    // chỉ định rõ tên bảng trong cơ sở dữ liệu
    [Table("Enrollment")]
    public class Enrollment
    {
        [Key]
        public int EnrollmentID { get; set; }

        // Dòng này của bạn đã đúng
        [ForeignKey("CourseDetail")]
        public int CourseDetailID { get; set; }
        public virtual CourseDetail CourseDetail { get; set; } // Lớp học đã đăng ký

        // Dòng này của bạn cũng đã đúng
        [ForeignKey("UserAccount")]
        public int UserID { get; set; }
        public virtual UserAccount UserAccount { get; set; } // Học viên đã đăng ký

        public DateTime EnrollmentDate { get; set; } = DateTime.Now;
   

        public int PaymentStatus { get; set; } // 0 = Chưa thanh toán, 1 = Đã thanh toán
    }
}