namespace WySport.Models
{
    public class User
    {
        public int user_id { get; set; }

        // --- 3 THUỘC TÍNH MỚI BỔ SUNG CHO TRANG HỒ SƠ ---
        public string username { get; set; }     // Tên đăng nhập
        public string address { get; set; }      // Địa chỉ giao hàng mặc định
        public string avatar_url { get; set; }   // Link chứa ảnh đại diện
        // ------------------------------------------------

        public string full_name { get; set; }
        public string email { get; set; }
        public string phone { get; set; }
        public bool is_active { get; set; }
    }
}