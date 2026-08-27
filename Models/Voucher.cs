using System;

namespace WySport.Models
{
    public class Voucher
    {
        public int voucher_id { get; set; }

        // Mã giảm giá (VD: MEGA50)
        public string code { get; set; }

        // Số tiền được giảm
        public decimal discount_amount { get; set; }

        // Giá trị đơn hàng tối thiểu để được áp dụng mã
        public decimal min_order_value { get; set; }

        // Hạn sử dụng của mã
        public DateTime expiration_date { get; set; }

        // Trạng thái (Còn dùng được hay bị khóa)
        public bool is_active { get; set; }
    }
}