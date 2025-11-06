using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    [Table("Teacher")]
    public class Teacher
    {
        [Key]
        public int TeacherID { get; set; }

        [Required, StringLength(100)]
        public string FullName { get; set; }

        [StringLength(10)]
        public string Gender { get; set; }

        public DateTime? BirthDate { get; set; }

        [StringLength(20)]
        public string Phone { get; set; }

        [StringLength(100)]
        public string Email { get; set; }

        [StringLength(255)]
        public string ImageUrl { get; set; }

        [StringLength(255)]
        public string Specialization { get; set; }

        public string Experience { get; set; }

        [StringLength(500)]
        public string Description { get; set; }

        public int? SalaryID { get; set; }

        public DateTime? CreatedAt { get; set; }

        public string Password { get; set; }

        public bool IsActive { get; set; } = true;

        // Liên kết
        [ForeignKey("SalaryID")]
        public Salary Salary { get; set; }

        public ICollection<TeachingSchedule> TeachingSchedules { get; set; }
        public ICollection<TeacherReview> Reviews { get; set; }
    }
}
