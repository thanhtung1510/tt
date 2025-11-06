using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using tt.Models;

namespace tt.Models
{
    [Table("TeacherReview")]
    public class TeacherReview
    {
        [Key]
        public int ReviewID { get; set; }

        public int TeacherID { get; set; }
        public int UserID { get; set; }

        public int Rating { get; set; }

        [StringLength(500)]
        public string Comment { get; set; }

        public DateTime CreatedAt { get; set; }

        public bool IsApproved { get; set; }

        [ForeignKey("TeacherID")]
        public Teacher Teacher { get; set; }

        [ForeignKey("UserID")]
        public UserAccount User { get; set; }
    }
}
