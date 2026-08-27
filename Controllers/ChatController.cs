using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.SignalR;
using System;
using System.Collections.Generic;
using WySport.Models;
using WySport.Hubs;
using System.Threading.Tasks;

namespace WySport.Controllers
{
    public class ChatController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IHubContext<ChatHub> _hubContext;

        // Tiêm IHubContext vào để Controller có thể mượn SignalR bắn thông báo cho Admin
        public ChatController(IConfiguration configuration, IHubContext<ChatHub> hubContext)
        {
            _configuration = configuration;
            _hubContext = hubContext;
        }

        // ===============================================
        // 1. API LẤY LỊCH SỬ CHAT CỦA KHÁCH HÀNG ĐANG LOGIN
        // ===============================================
        [HttpGet]
        public IActionResult GetHistory()
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            List<ChatMessage> history = new List<ChatMessage>();
            string connStr = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                // Lấy tất cả tin nhắn của user này, xếp theo thứ tự cũ -> mới
                string sql = "SELECT * FROM ChatMessages WHERE user_id = @uId ORDER BY created_at ASC";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@uId", userId);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            history.Add(new ChatMessage
                            {
                                message_id = Convert.ToInt32(reader["message_id"]),
                                user_id = Convert.ToInt32(reader["user_id"]),
                                is_from_admin = Convert.ToBoolean(reader["is_from_admin"]),
                                message_content = reader["message_content"].ToString(),
                                created_at = Convert.ToDateTime(reader["created_at"])
                            });
                        }
                    }
                }
            }
            return Json(history); // Trả về dạng JSON cho JavaScript xử lý
        }

        // ===============================================
        // 2. API LƯU TIN NHẮN KHÁCH GỬI VÀ BÁO CHO ADMIN
        // ===============================================
        [HttpPost]
        public async Task<IActionResult> SendMessage([FromBody] ChatMessage model)
        {
            var userId = HttpContext.Session.GetString("UserId");
            var fullName = HttpContext.Session.GetString("FullName");
            if (string.IsNullOrEmpty(userId) || string.IsNullOrWhiteSpace(model.message_content)) return Unauthorized();

            string connStr = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                // Lưu tin nhắn vào Database (is_from_admin = 0 vì đây là khách gửi)
                string sql = "INSERT INTO ChatMessages (user_id, is_from_admin, message_content, created_at, is_read) VALUES (@uId, 0, @msg, GETDATE(), 0)";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@uId", userId);
                    cmd.Parameters.AddWithValue("@msg", model.message_content.Trim());
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }

            // Dùng SignalR bắn một tín hiệu "ReceiveMessageFromCustomer" ngay lập tức sang màn hình của tất cả Admin
            await _hubContext.Clients.Group("Admins").SendAsync("ReceiveMessageFromCustomer", userId, fullName, model.message_content);

            return Ok();
        }
    }
}