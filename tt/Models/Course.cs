using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    [Table("Course")]
    public class Course
    {
        [Key]
        public int CourseID { get; set; }

        public int? UserID { get; set; }

     
        public string CourseName { get; set; }

      
        public string Subtitle { get; set; }   // Ví dụ: Nghe, Nói, Đọc, Viết toàn diện

      
        public string ShortDescription { get; set; } // Mô tả ngắn hiển thị trong card

        // Quan hệ 1-n với CourseDetail
        public virtual ICollection<CourseDetail> CourseDetails { get; set; }
    }
}
