using System;
using System.Collections.Generic;

namespace WySport.Models
{
    // Lớp này ánh xạ với bảng Order_Items trong SQL
    public class OrderItem
    {
        public int order_item_id { get; set; }
        public int order_id { get; set; }
        public int product_id { get; set; }
        public int quantity { get; set; }
        public decimal price { get; set; } // Sẽ nhận dữ liệu từ cột price_at_time trong CSDL

        // Cột phụ để hiển thị tên sản phẩm ra màn hình
        public string product_name { get; set; }

        // MỚI THÊM: Tự động tính Thành tiền
        public decimal Total => quantity * price;
    }

    // Lớp gom chung Đơn hàng và Danh sách món hàng để đưa lên View
    public class OrderDetailsViewModel
    {
        // Nhớ đảm bảo class Order của bạn đã có thuộc tính cancel_reason nhé!
        public Order OrderInfo { get; set; }
        public List<OrderItem> Items { get; set; } = new List<OrderItem>();
    }
}