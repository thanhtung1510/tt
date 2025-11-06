using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    [Table("OrderDetail")]
    public class OrderDetail
    {
        public int OrderDetailID { get; set; }
        public int OrderID { get; set; }
        public int BookID { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }

        //ket noi khoa ngoai
        public Order? Order { get; set; }
        public Book? Book { get; set; }
    }
}
