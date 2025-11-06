using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    [Table("AdminAccount")]
    public class AdminAccount
    {
        [Key]
        public int AdminID { get; set; }
        public string AdminName { get; set; } 
        public string Password { get; set; } 

   
        public bool? IsActive { get; set; }


    }
}
