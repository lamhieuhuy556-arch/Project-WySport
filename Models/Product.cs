using System;
using System.Collections.Generic;

namespace WySport.Models
{
    public class Product
    {
        public int product_id { get; set; }
        public string product_name { get; set; }
        public int category_id { get; set; }
        public int brand_id { get; set; }
        public decimal base_price { get; set; }

        // ĐÃ THÊM: Giá giảm (Giá khuyến mãi)
        public decimal discount_price { get; set; }

        public string description { get; set; }
        public DateTime created_at { get; set; }

        // Đường dẫn lưu ảnh đại diện sản phẩm
        public string image_url { get; set; }

        // Các trường phụ (chỉ dùng hiển thị, không lưu vào bảng Products)
        public string category_name { get; set; }
        public string brand_name { get; set; }

        // Danh sách chứa các ảnh phụ (Gallery)
        public List<string> GalleryImages { get; set; } = new List<string>();
    }
}