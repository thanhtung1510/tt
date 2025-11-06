using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    [Table("Salary")]
    public class Salary
    {
        [Key]
        public int SalaryID { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal BasicSalary { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Bonus { get; set; }

        [Required]
        public DateTime PayDate { get; set; }

        [ForeignKey("Teacher")]
        public int? TeacherID { get; set; }   // Cho phép null (vì Checked)

        [Column(TypeName = "decimal(18,2)")]
        public decimal? AllowanceMoney { get; set; }

        // Cột computed trong SQL (BasicSalary * 0.09)
        // Không cần map trực tiếp vào DB nếu EF tự đọc từ DB, dùng NotMapped để tránh lỗi khi save
        [NotMapped]
        public decimal BaohiemMoney
        {
            get { return BasicSalary * 0.09m; }
        }

        // Liên kết navigation property với bảng Teacher
        public virtual Teacher? Teacher { get; set; }
    }
}
