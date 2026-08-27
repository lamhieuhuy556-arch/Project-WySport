using System;

namespace WySport.Models
{
    public class ProductVariant
    {
        public int variant_id { get; set; }
        public int product_id { get; set; }
        public string sku { get; set; }          // Cột chứa mã SKU (Mã kho/phân loại)
        public string size { get; set; }         // VD: S, M, L, 39, 40...
        public string color { get; set; }        // VD: Đỏ, Đen, Trắng...
        public int stock_quantity { get; set; }  // Số lượng tồn kho của riêng cái size/màu đó

        // ĐÃ THÊM: Thuộc tính để lưu ảnh riêng cho từng phân loại màu sắc
        public string image_url { get; set; }

        // Cột phụ để hiển thị tên sản phẩm ra View
        public string product_name { get; set; }
    }
}