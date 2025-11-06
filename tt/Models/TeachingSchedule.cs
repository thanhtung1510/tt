using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using tt.Models;

namespace tt.Models
{
    [Table("TeachingSchedule")]
    public class TeachingSchedule
    {
        [Key]
        public int ScheduleID { get; set; }

        public int TeacherID { get; set; }

        [StringLength(100)]
        public string CourseName { get; set; }

        [StringLength(50)]
        public string ClassRoom { get; set; }

        [StringLength(20)]
        public string DayOfWeek { get; set; }

        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }

        public DateTime? WeekStart { get; set; }
        public DateTime? WeekEnd { get; set; }

        [ForeignKey("TeacherID")]
        public Teacher Teacher { get; set; }
    }
}
