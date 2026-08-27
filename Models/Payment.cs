using System;

namespace WySport.Models
{
    public class Payment
    {
        public int payment_id { get; set; }
        public int order_id { get; set; } // Liên kết với mã đơn hàng

        public string payment_method { get; set; } // VD: Tiền mặt (COD), VNPay, MoMo...
        public decimal amount { get; set; }        // Số tiền thanh toán
        public DateTime payment_date { get; set; } // Ngày giao dịch
        public string payment_status { get; set; } // Trạng thái: Chờ thanh toán, Đã thanh toán, Hoàn tiền...

        // Thuộc tính phụ này dùng để hiển thị tên khách hàng ra bảng cho dễ nhìn (không có trong SQL)
        public string customer_name { get; set; }
    }
}