namespace WySport.Models
{
    public class CartItem
    {
        public int product_id { get; set; }

        // --- 3 THUỘC TÍNH MỚI BỔ SUNG CHO TÍNH NĂNG PHÂN LOẠI ---
        public int variant_id { get; set; } // Chứa mã phân loại (Để phân biệt các Size/Màu khác nhau)
        public string size { get; set; }    // Kích cỡ khách chọn (VD: XL, 42)
        public string color { get; set; }   // Màu sắc khách chọn (VD: Đỏ, Đen)
        // -------------------------------------------------------

        public string product_name { get; set; }
        public string image_url { get; set; }
        public decimal price { get; set; }
        public int quantity { get; set; }

        // Tự động tính Thành tiền = Giá x Số lượng
        public decimal Total => price * quantity;
    }
}