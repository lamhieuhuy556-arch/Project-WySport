using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.SignalR;
using System;
using System.Collections.Generic;
using WySport.Models;
using WySport.Hubs;
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace WySport.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ChatController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IHubContext<ChatHub> _hubContext;

        public ChatController(IConfiguration configuration, IHubContext<ChatHub> hubContext)
        {
            _configuration = configuration;
            _hubContext = hubContext;
        }

        // ==========================================
        // 1. HIỂN THỊ TRANG QUẢN LÝ CHAT
        // ==========================================
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            List<dynamic> chatUsers = new List<dynamic>();
            string connStr = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                // Lấy danh sách những Khách hàng đã từng chat, sắp xếp người mới chat lên đầu
                string sql = @"
                    SELECT u.user_id, u.full_name, 
                           (SELECT COUNT(*) FROM ChatMessages WHERE user_id = u.user_id AND is_from_admin = 0 AND is_read = 0) AS unread_count,
                           MAX(c.created_at) AS last_chat_time
                    FROM Users u
                    JOIN ChatMessages c ON u.user_id = c.user_id
                    GROUP BY u.user_id, u.full_name
                    ORDER BY last_chat_time DESC";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            chatUsers.Add(new
                            {
                                UserId = Convert.ToInt32(reader["user_id"]),
                                FullName = reader["full_name"].ToString(),
                                UnreadCount = Convert.ToInt32(reader["unread_count"])
                            });
                        }
                    }
                }
            }
            ViewBag.ChatUsers = chatUsers;
            return View();
        }

        // ==========================================
        // 2. LẤY LỊCH SỬ CHAT CỦA 1 KHÁCH HÀNG
        // ==========================================
        [HttpGet]
        public IActionResult GetHistory(int userId)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return Unauthorized();

            List<ChatMessage> history = new List<ChatMessage>();
            string connStr = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                // Khi Admin bấm vào xem, tự động đánh dấu toàn bộ tin nhắn của người này là "Đã Đọc" (is_read = 1)
                string sqlUpdate = "UPDATE ChatMessages SET is_read = 1 WHERE user_id = @uId AND is_from_admin = 0";
                using (SqlCommand cmdUpd = new SqlCommand(sqlUpdate, conn))
                {
                    cmdUpd.Parameters.AddWithValue("@uId", userId);
                    cmdUpd.ExecuteNonQuery();
                }

                // Lấy lịch sử chat
                string sql = "SELECT * FROM ChatMessages WHERE user_id = @uId ORDER BY created_at ASC";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@uId", userId);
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
            return Json(history);
        }

        // ==========================================
        // 3. ADMIN GỬI TIN NHẮN CHO KHÁCH
        // ==========================================
        [HttpPost]
        public async Task<IActionResult> SendMessage([FromBody] ChatMessage model)
        {
            if (HttpContext.Session.GetString("Role") != "Admin" || string.IsNullOrWhiteSpace(model.message_content)) return Unauthorized();

            string connStr = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                // Lưu tin nhắn vào DB (is_from_admin = 1)
                string sql = "INSERT INTO ChatMessages (user_id, is_from_admin, message_content, created_at, is_read) VALUES (@uId, 1, @msg, GETDATE(), 1)";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@uId", model.user_id);
                    cmd.Parameters.AddWithValue("@msg", model.message_content.Trim());
                    cmd.ExecuteNonQuery();
                }
            }

            // SignalR: Bắn tin nhắn chớp nhoáng về màn hình của đúng Khách hàng đó
            await _hubContext.Clients.Group($"Customer_{model.user_id}").SendAsync("ReceiveMessageFromAdmin", model.message_content);

            return Ok();
        }
        // ==========================================
        // 4. XÓA CUỘC TRÒ CHUYỆN
        // ==========================================
        [HttpPost]
        public async Task<IActionResult> DeleteHistory(int userId)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return Unauthorized();

            string connStr = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                // Xóa toàn bộ tin nhắn của khách hàng này trong Database
                string sql = "DELETE FROM ChatMessages WHERE user_id = @uId";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@uId", userId);
                    cmd.ExecuteNonQuery();
                }
            }

            // Tín hiệu Real-time: Báo cho màn hình của Khách hàng tự động reset chat
            await _hubContext.Clients.Group($"Customer_{userId}").SendAsync("ReceiveClearChat");

            return Ok();
        }
    }
}