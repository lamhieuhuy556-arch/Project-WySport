using System;

namespace WySport.Models
{
    public class ChatMessage
    {
        public int message_id { get; set; }
        public int user_id { get; set; }
        public bool is_from_admin { get; set; }
        public string message_content { get; set; }
        public DateTime created_at { get; set; }
        public bool is_read { get; set; }

        // Trường phụ để hiển thị tên người gửi (không lưu vào DB bảng này)
        public string sender_name { get; set; }
    }
}