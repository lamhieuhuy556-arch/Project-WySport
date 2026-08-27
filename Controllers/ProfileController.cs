using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using WySport.Models;
using BCrypt.Net;

namespace WySport.Controllers
{
    public class ProfileController : Controller
    {
        private readonly IConfiguration _configuration;

        public ProfileController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ==========================================
        // 1. HIỂN THỊ TRANG HỒ SƠ
        // ==========================================
        [HttpGet]
        public IActionResult Index()
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr))
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để xem hồ sơ!";
                return RedirectToAction("Index", "Home");
            }

            int userId = int.Parse(userIdStr);
            User currentUser = GetCurrentUser(userId);
            return View(currentUser);
        }

        // ==========================================
        // 2. CẬP NHẬT THÔNG TIN & LƯU ẢNH ĐÃ CẮT
        // ==========================================
        [HttpPost]
        public IActionResult Update(User model, IFormFile AvatarFile, string CroppedAvatarBase64)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Index", "Home");

            int userId = int.Parse(userIdStr);
            string connStr = _configuration.GetConnectionString("DefaultConnection");
            string avatarUrl = model.avatar_url; // Giữ lại ảnh cũ mặc định

            // ƯU TIÊN 1: Xử lý ảnh đã được cắt từ giao diện (định dạng Base64)
            if (!string.IsNullOrEmpty(CroppedAvatarBase64))
            {
                try
                {
                    string base64Data = CroppedAvatarBase64.Split(',')[1];
                    byte[] imageBytes = Convert.FromBase64String(base64Data);

                    string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "avatars");
                    if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                    string fileName = $"user_{userId}_{DateTime.Now.Ticks}.png";
                    string filePath = Path.Combine(uploadDir, fileName);

                    System.IO.File.WriteAllBytes(filePath, imageBytes);
                    avatarUrl = "/images/avatars/" + fileName;
                }
                catch (Exception)
                {
                    TempData["ErrorMessage"] = "Có lỗi xảy ra khi xử lý ảnh đại diện!";
                }
            }
            // DỰ PHÒNG 2: Xử lý file ảnh upload truyền thống (nếu khách không dùng công cụ cắt)
            else if (AvatarFile != null && AvatarFile.Length > 0)
            {
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "avatars");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                string fileName = $"user_{userId}_{DateTime.Now.Ticks}{Path.GetExtension(AvatarFile.FileName)}";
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
                               SET full_name = @name, phone = @phone, address = @address, avatar_url = @avatar 
                               WHERE user_id = @id";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@name", model.full_name ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@phone", model.phone ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@address", model.address ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@avatar", avatarUrl ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@id", userId);

                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("FullName", model.full_name ?? "");
            HttpContext.Session.SetString("AvatarUrl", avatarUrl ?? "/images/default-avatar.png");

            TempData["SuccessMessage"] = "Đã cập nhật hồ sơ cá nhân thành công!";
            return RedirectToAction("Index");
        }

        // ==========================================
        // 3. HIỂN THỊ TRANG ĐỔI MẬT KHẨU
        // ==========================================
        [HttpGet]
        public IActionResult ChangePassword()
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Index", "Home");

            int userId = int.Parse(userIdStr);
            User currentUser = GetCurrentUser(userId);

            return View(currentUser);
        }

        // ==========================================
        // 4. XỬ LÝ LƯU MẬT KHẨU MỚI
        // ==========================================
        [HttpPost]
        public IActionResult ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Index", "Home");

            int userId = int.Parse(userIdStr);
            User currentUser = GetCurrentUser(userId);

            if (string.IsNullOrEmpty(oldPassword) || string.IsNullOrEmpty(newPassword) || string.IsNullOrEmpty(confirmPassword))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ thông tin!";
                return View(currentUser);
            }

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu mới và Xác nhận mật khẩu không khớp!";
                return View(currentUser);
            }

            string connStr = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string checkSql = "SELECT password_hash FROM Users WHERE user_id = @id";
                string currentPasswordHash = "";

                using (SqlCommand cmdCheck = new SqlCommand(checkSql, conn))
                {
                    cmdCheck.Parameters.AddWithValue("@id", userId);
                    var result = cmdCheck.ExecuteScalar();
                    if (result != null) currentPasswordHash = result.ToString();
                }

                if (!BCrypt.Net.BCrypt.Verify(oldPassword, currentPasswordHash))
                {
                    ViewBag.Error = "Mật khẩu hiện tại không chính xác!";
                    return View(currentUser);
                }

                string newPasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
                string updateSql = "UPDATE Users SET password_hash = @newPass WHERE user_id = @id";
                using (SqlCommand cmdUpdate = new SqlCommand(updateSql, conn))
                {
                    cmdUpdate.Parameters.AddWithValue("@newPass", newPasswordHash);
                    cmdUpdate.Parameters.AddWithValue("@id", userId);
                    cmdUpdate.ExecuteNonQuery();
                }
            }

            ViewBag.Success = "Đổi mật khẩu thành công!";
            return View(currentUser);
        }

        // ==========================================
        // HÀM HỖ TRỢ LẤY THÔNG TIN USER TỪ DATABASE
        // ==========================================
        private User GetCurrentUser(int userId)
        {
            User user = new User();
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
                            user.user_id = Convert.ToInt32(reader["user_id"]);
                            user.full_name = reader["full_name"] != DBNull.Value ? reader["full_name"].ToString() : "";
                            user.email = reader["email"] != DBNull.Value ? reader["email"].ToString() : "";
                            user.phone = reader["phone"] != DBNull.Value ? reader["phone"].ToString() : "";
                            user.address = reader["address"] != DBNull.Value ? reader["address"].ToString() : "";
                            user.avatar_url = reader["avatar_url"] != DBNull.Value ? reader["avatar_url"].ToString() : "/images/default-avatar.png";
                        }
                    }
                }
            }
            return user;
        }
    }
}