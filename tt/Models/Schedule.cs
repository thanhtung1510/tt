using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    public class Schedule
    {
        [Key]
        public int ScheduleID { get; set; }

        [ForeignKey("CourseDetail")]
        public int CourseDetailID { get; set; }
        public virtual CourseDetail CourseDetail { get; set; }

        [ForeignKey("Teacher")]
        public int TeacherID { get; set; }
        public virtual Teacher Teacher { get; set; }

        [Required]
        public DateTime SessionStartTime { get; set; }
        [Required]
        public DateTime SessionEndTime { get; set; }

        [StringLength(255)]
        public string? Location { get; set; } // <-- Thêm ?

        // === SỬA 2 DÒNG NÀY ===
        [StringLength(500)]
        public string? ChangeReason { get; set; } // <-- Thêm ? (Cho phép null)

        [ForeignKey("TargetSchedule")]
        public int? TargetScheduleID { get; set; }

        public virtual Schedule? TargetSchedule { get; set; } // <-- Thêm ? (Cho phép null)
        // === HẾT PHẦN SỬA ===

        [Required]
        public int SessionStatus { get; set; }
    }
}