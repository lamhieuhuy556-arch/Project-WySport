using System;

namespace WySport.Models
{
    public class Order
    {
        public int order_id { get; set; }
        public int user_id { get; set; } // ID của khách hàng

        // Thông tin giao hàng
        public string customer_name { get; set; }
        public string phone { get; set; }
        public string address { get; set; }

        // Tổng tiền và Ngày đặt
        public decimal total_amount { get; set; }
        public DateTime order_date { get; set; }

        // Trạng thái đơn hàng (VD: Đã xác nhận, Đang giao, Hoàn thành, Đã hủy)
        public string status { get; set; }
        public string cancel_reason { get; set; }
    }
}