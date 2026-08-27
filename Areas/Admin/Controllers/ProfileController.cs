using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using WySport.Models;

namespace WySport.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ProfileController : Controller
    {
        private readonly IConfiguration _configuration;

        public ProfileController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ==========================================
        // 1. HIỂN THỊ HỒ SƠ ADMIN
        // ==========================================
        [HttpGet]
        public IActionResult Index()
        {
            // Bắt buộc phải là Admin mới được vào
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Index", "Home", new { area = "" });

            int userId = int.Parse(HttpContext.Session.GetString("UserId"));
            User adminUser = new User();
            string connStr = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT * FROM Users WHERE user_id = @id";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", userId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            adminUser.user_id = Convert.ToInt32(reader["user_id"]);
                            adminUser.full_name = reader["full_name"] != DBNull.Value ? reader["full_name"].ToString() : "Admin WySport";
                            adminUser.email = reader["email"] != DBNull.Value ? reader["email"].ToString() : "";
                            adminUser.phone = reader["phone"] != DBNull.Value ? reader["phone"].ToString() : "";
                            adminUser.address = reader["address"] != DBNull.Value ? reader["address"].ToString() : "";
                            adminUser.avatar_url = reader["avatar_url"] != DBNull.Value ? reader["avatar_url"].ToString() : "/images/default-avatar.png";
                        }
                    }
                }
            }
            return View(adminUser);
        }

        // ==========================================
        // 2. LƯU CẬP NHẬT HỒ SƠ ADMIN
        // ==========================================
        [HttpPost]
        public IActionResult Update(User model, IFormFile AvatarFile)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Index", "Home", new { area = "" });

            int userId = int.Parse(HttpContext.Session.GetString("UserId"));
            string connStr = _configuration.GetConnectionString("DefaultConnection");
            string avatarUrl = model.avatar_url;

            // Xử lý Upload ảnh cho Admin
            if (AvatarFile != null && AvatarFile.Length > 0)
            {
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "avatars");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                string fileName = $"admin_{userId}_{DateTime.Now.Ticks}{Path.GetExtension(AvatarFile.FileName)}";
                string filePath = Path.Combine(uploadDir, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    AvatarFile.CopyTo(stream);
                }
                avatarUrl = "/images/avatars/" + fileName;
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"UPDATE Users 
                               SET full_name = @name, phone = @phone, email = @email, address = @address, avatar_url = @avatar 
                               WHERE user_id = @id";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@name", model.full_name ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@phone", model.phone ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@email", model.email ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@address", model.address ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@avatar", avatarUrl ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@id", userId);

                    cmd.ExecuteNonQuery();
                }
            }

            // Lưu Session để Header Admin cập nhật tên và ảnh
            HttpContext.Session.SetString("FullName", model.full_name ?? "Admin");
            HttpContext.Session.SetString("AvatarUrl", avatarUrl ?? "/images/default-avatar.png");

            TempData["SuccessMessage"] = "Cập nhật hồ sơ Quản trị viên thành công!";
            return RedirectToAction("Index");
        }
    }
}