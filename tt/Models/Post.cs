
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace tt.Models
{
    [Table("Post")]
    public class Post
    {
        [Key]
        public int PostID { get; set; }

        public string Title { get; set; }

    
        public string? Abstract { get; set; } // mô tả ngắn

        public string? Contents { get; set; } // nội dung đầy đủ

    
        public string? Images { get; set; } // đường dẫn ảnh

 
        public string? Link { get; set; }

        public string? Author { get; set; }

        public DateTime? CreatedDate { get; set; }

        public bool IsActive { get; set; }

        public int? PostOrder { get; set; }

        public int? MenuID { get; set; }

        public int? Category { get; set; }

        public int? Status { get; set; }
        public virtual ICollection<PostComment> Comments { get; set; } = new List<PostComment>();
    }
}
