using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    [Table("Order")]
    public class Order
    {
        public int OrderID { get; set; }
        public int UserID { get; set; }
        public decimal Total { get; set; }
        public string OrderStatus { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        //ket noi khoa ngoai
        public UserAccount? User { get; set; }
        public ICollection<OrderDetail>? OrderDetails { get; set; }
    }
}