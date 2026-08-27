using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WySport.Models
{
    [Table("Reviews")]
    public class Review
    {
        [Key]
        public int review_id { get; set; }

        [Required]
        public int product_id { get; set; }

        [Required]
        public int user_id { get; set; }

        // --- CỘT MỚI THÊM CHO LUỒNG XÁC NHẬN NHẬN HÀNG ---
        [Required]
        public int order_id { get; set; } // Bắt buộc phải có để biết đánh giá từ đơn hàng nào

        [Required]
        [Range(1, 5, ErrorMessage = "Số sao phải từ 1 đến 5")]
        public int rating { get; set; } // Số sao đánh giá (1-5)

        public string comment { get; set; } // Nội dung bình luận

        // --- CÁC CỘT MỚI ĐỂ TỐI ƯU TÍNH NĂNG ---
        public string image_urls { get; set; } // Lưu link ảnh khách chụp giày, áo, vợt...

        public bool status { get; set; } = true; // true = Hiển thị, false = Ẩn

        public DateTime created_at { get; set; } = DateTime.Now;

        public DateTime? updated_at { get; set; } // Nullable (?) vì lúc mới tạo chưa có ngày sửa

        // --- CÁC CỘT MƯỢN TỪ BẢNG KHÁC (DTO / VIEW MODEL) ---
        // [NotMapped] giúp hệ thống hiểu đây chỉ là biến dùng tạm trên code, 
        // không lưu vào database để tránh lỗi "Invalid column name".
        [NotMapped]
        public string product_name { get; set; }

        [NotMapped]
        public string customer_name { get; set; }
    }
}