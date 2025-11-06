using System.ComponentModel.DataAnnotations;

namespace tt.Areas.Admin.Models // Đảm bảo namespace này là đúng
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập Tên đăng nhập hoặc SĐT")]
        public string UserName { get; set; } // Sẽ chứa "tung" hoặc SĐT

        [Required(ErrorMessage = "Vui lòng nhập Mật khẩu")]
        [DataType(DataType.Password)]
        public string Password { get; set; }
    }
}