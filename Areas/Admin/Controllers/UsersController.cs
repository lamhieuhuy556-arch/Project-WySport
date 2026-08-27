using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using WySport.Models;

namespace WySport.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class UsersController : Controller
    {
        private readonly IConfiguration _configuration;

        public UsersController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ==========================================================
        // 1. HIỂN THỊ DANH SÁCH (INDEX)
        // ==========================================================
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            List<User> userList = new List<User>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "SELECT * FROM Users ORDER BY user_id DESC";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                userList.Add(new User
                                {
                                    user_id = Convert.ToInt32(reader["user_id"]),
                                    full_name = reader["full_name"].ToString(),
                                    email = reader["email"].ToString(),
                                    phone = reader["phone"] != DBNull.Value ? reader["phone"].ToString() : "",
                                    is_active = reader["is_active"] != DBNull.Value ? Convert.ToBoolean(reader["is_active"]) : true
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi tải dữ liệu: " + ex.Message;
            }

            return View(userList);
        }

        // ==========================================================
        // 2. FORM THÊM MỚI (GET)
        // ==========================================================
        [HttpGet]
        public IActionResult Create()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });
            return View();
        }

        // ==========================================================
        // 3. XỬ LÝ LƯU NGƯỜI DÙNG MỚI (POST)
        // ==========================================================
        [HttpPost]
        public IActionResult Create(User model)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    // Lưu ý: Nếu bảng Users của bạn bắt buộc có password, tôi tạm gán mặc định là '123456'
                    string sql = "INSERT INTO Users (full_name, email, phone, is_active, password) VALUES (@name, @email, @phone, 1, '123456')";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", model.full_name ?? "");
                        cmd.Parameters.AddWithValue("@email", model.email ?? "");
                        cmd.Parameters.AddWithValue("@phone", model.phone ?? "");
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = "Đã thêm người dùng thành công! Mật khẩu mặc định: 123456";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi thêm: " + ex.Message;
                return View(model);
            }

            return RedirectToAction("Index");
        }

        // ==========================================================
        // 4. FORM SỬA THÔNG TIN (GET)
        // ==========================================================
        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            User user = new User();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "SELECT * FROM Users WHERE user_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                user.user_id = Convert.ToInt32(reader["user_id"]);
                                user.full_name = reader["full_name"].ToString();
                                user.email = reader["email"].ToString();
                                user.phone = reader["phone"] != DBNull.Value ? reader["phone"].ToString() : "";
                            }
                            else
                            {
                                TempData["ErrorMessage"] = "Không tìm thấy người dùng!";
                                return RedirectToAction("Index");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi: " + ex.Message;
                return RedirectToAction("Index");
            }

            return View(user);
        }

        // ==========================================================
        // 5. LƯU THÔNG TIN ĐÃ SỬA (POST)
        // ==========================================================
        [HttpPost]
        public IActionResult Edit(User model)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "UPDATE Users SET full_name = @name, email = @email, phone = @phone WHERE user_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", model.full_name ?? "");
                        cmd.Parameters.AddWithValue("@email", model.email ?? "");
                        cmd.Parameters.AddWithValue("@phone", model.phone ?? "");
                        cmd.Parameters.AddWithValue("@id", model.user_id);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = "Đã cập nhật thông tin thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi cập nhật: " + ex.Message;
                return View(model);
            }

            return RedirectToAction("Index");
        }

        // ==========================================================
        // 6. XÓA NGƯỜI DÙNG (DELETE)
        // ==========================================================
        public IActionResult Delete(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "DELETE FROM Users WHERE user_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = "Đã xóa người dùng thành công!";
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547) // Lỗi khóa ngoại
                    TempData["ErrorMessage"] = "Không thể xóa người dùng này vì họ đã có đơn hàng/đánh giá trong hệ thống!";
                else
                    TempData["ErrorMessage"] = "Lỗi DB: " + ex.Message;
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi hệ thống: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ==========================================================
        // 7. KHÓA / MỞ KHÓA TÀI KHOẢN 
        // ==========================================================
        public IActionResult ToggleStatus(int id, bool currentStatus)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            bool newStatus = !currentStatus;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "UPDATE Users SET is_active = @status WHERE user_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@status", newStatus);
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = newStatus ? "Đã Mở khóa tài khoản!" : "Đã Khóa tài khoản!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi trạng thái: " + ex.Message;
            }

            return RedirectToAction("Index");
        }
    }
}