using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using tt.Models;
namespace tt.Models
{
    [Table("CourseDetail")] // Tên bảng trong CSDL
    public class CourseDetail
    {
        [Key] // Khóa chính
        public int CourseDetailID { get; set; }

        [ForeignKey("Course")] // Khóa ngoại tới Course
        public int CourseID { get; set; }
        public virtual Course Course { get; set; } // Thuộc tính điều hướng

        [ForeignKey("Teacher")] // Khóa ngoại tới Teacher
        public int TeacherID { get; set; }
        public virtual Teacher Teacher { get; set; } // Thuộc tính điều hướng

        [Required]
        [StringLength(200)]
        public string ClassTitle { get; set; } // Tiêu đề lớp

        public string Description { get; set; } // Mô tả

        [StringLength(255)]
        public string ImageURL { get; set; } // Ảnh bìa

        [Required]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal Price { get; set; } // Giá

        [StringLength(100)]
        public string Duration { get; set; } // Thời lượng

        [DataType(DataType.Date)]
        public DateTime? StartDate { get; set; } // Ngày khai giảng

        [Required]
        public int ClassType { get; set; } // 0 = Online, 1 = Offline

        [Required]
        public int Status { get; set; } // 0 = Sắp mở, 1 = Đã kết thúc
        public virtual ICollection<Schedule> Schedules { get; set; } // <-- Thêm dòng này
        public virtual ICollection<Enrollment> Enrollments { get; set; }
    }
}