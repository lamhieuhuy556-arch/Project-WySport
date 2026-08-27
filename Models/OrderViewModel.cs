using System;

namespace WySport.Models
{
    public class OrderViewModel
    {
        public int order_id { get; set; }
        public decimal total_amount { get; set; }
        public string order_status { get; set; }
        public DateTime created_at { get; set; }
        public string shipping_address { get; set; }
        public string cancel_reason { get; set; }
    }
}