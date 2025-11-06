using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    [Table("Cart")]
    public class Cart
    {
        [Key]
        public int CartID { get; set; } // Khóa chính của bảng Cart

        // Dùng 'int?' (nullable) vì database cho phép NULL
        public int UserID { get; set; }
        public int BookID { get; set; }
        public int Quantity { get; set; }

        // === Navigation Properties ===
        // Giúp chúng ta lấy thông tin User và Book từ Cart

        [ForeignKey("UserID")]
        public virtual UserAccount? User { get; set; }

        [ForeignKey("BookID")]
        public virtual Book? Book { get; set; }
    }
}