using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    [Table("Book")]
    public class Book
    {
        public int BookID { get; set; }
        public int? UserID { get; set; }
        public string NameBook { get; set; }

        public decimal Price { get; set; }
        public int Stock { get; set; }
        public string Image { get; set; }
        public string Category { get; set; }
        public virtual ICollection<BookReview> Reviews { get; set; } = new List<BookReview>();



    }

}
