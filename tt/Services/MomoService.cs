using System;
using System.Security.Cryptography;
using System.Text;

namespace tt.Services
{
    public class MomoService
    {
        // === PHẦN 1: THIẾT LẬP CÁC KHÓA API (DÙNG GIẢ LẬP) ===
        // 
        // SAU NÀY, KHI CÓ KEY THẬT, BẠN SẼ THAY THẾ CHÚNG VÀO ĐÂY
        // LƯU Ý: Cách tốt nhất là lưu chúng trong file appsettings.json
        // nhưng hiện tại để đơn giản, chúng ta sẽ để ở đây.
        //
        private readonly string _partnerCode = "YOUR_DUMMY_PARTNER_CODE";
        private readonly string _accessKey = "YOUR_DUMMY_ACCESS_KEY";
        private readonly string _secretKey = "YOUR_DUMMY_SECRET_KEY";

        // Đây là 2 URL MoMo cung cấp: 1 cho thử nghiệm, 1 cho chạy thật
        // Chúng ta đang dùng URL thử nghiệm (sandbox)
        private readonly string _momoApiEndpoint = "https://test-payment.momo.vn/v2/gateway/api/create";

        // URL mà MoMo sẽ gọi về server của BẠN để báo thanh toán thành công
        // (Chúng ta sẽ tạo API này ở Bước 3)
        private readonly string _notifyUrl = "https://your-website.com/Payment/MomoNotify";

        // URL mà người dùng sẽ quay về website của BẠN sau khi thanh toán
        private readonly string _returnUrl = "https://your-website.com/Payment/PaymentSuccess";


        // === PHẦN 2: HÀM TẠO CHỮ KÝ BẢO MẬT (SIGNATURE) ===
        // 
        // MoMo dùng chữ ký này để đảm bảo dữ liệu không bị sửa đổi
        // trên đường truyền.
        //
        private string GenerateSignature(string rawData)
        {
            using (HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_secretKey)))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(rawData));
                return BitConverter.ToString(hash).Replace("-", "").ToLower();
            }
        }

        // === PHẦN 3: HÀM TẠO YÊU CẦU THANH TOÁN (SẼ LÀM Ở BƯỚC 2) ===
        //
        // Hàm này sẽ nhận (số tiền, mã đơn hàng) và trả về (payUrl)
        //
        public string CreatePaymentRequest(int enrollmentId, string orderInfo, long amount)
        {
            // Tạm thời, chúng ta sẽ trả về một URL giả lập
            // Ở bước tiếp theo, chúng ta sẽ điền logic thật vào đây
            Console.WriteLine("Đã gọi CreatePaymentRequest (Mô phỏng)");

            // Logic tạo payUrl thật sẽ được thêm vào đây...

            // Trả về một URL giả để test giao diện
            // Chúng ta dùng một mã QR "Rick Roll" nổi tiếng để test :)
            return "https://upload.wikimedia.org/wikipedia/commons/thumb/d/d0/QR_code_for_mobile_English_Wikipedia.svg/1200px-QR_code_for_mobile_English_Wikipedia.svg.png";
        }


        // === PHẦN 4: HÀM XÁC THỰC KHI MOMO GỌI VỀ (SẼ LÀM Ở BƯỚC 3) ===
        public bool ValidateSignature(string receivedSignature, string rawData)
        {
            string expectedSignature = GenerateSignature(rawData);
            return expectedSignature.Equals(receivedSignature);
        }
    }
}