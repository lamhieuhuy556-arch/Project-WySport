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
    public class VouchersController : Controller
    {
        private readonly IConfiguration _configuration;

        public VouchersController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ==========================================================
        // 1. HIỂN THỊ DANH SÁCH MÃ GIẢM GIÁ
        // ==========================================================
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            List<Voucher> voucherList = new List<Voucher>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "SELECT * FROM Vouchers ORDER BY voucher_id DESC";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                voucherList.Add(new Voucher
                                {
                                    voucher_id = Convert.ToInt32(reader["voucher_id"]),
                                    code = reader["code"].ToString(),
                                    discount_amount = Convert.ToDecimal(reader["discount_amount"]),
                                    min_order_value = Convert.ToDecimal(reader["min_order_value"]),
                                    expiration_date = Convert.ToDateTime(reader["expiration_date"]),
                                    is_active = Convert.ToBoolean(reader["is_active"])
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi tải dữ liệu: " + ex.Message;
            }

            return View(voucherList);
        }

        // ==========================================================
        // 2. HIỂN THỊ FORM TẠO MÃ KHUYẾN MÃI (GET)
        // ==========================================================
        [HttpGet]
        public IActionResult Create()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });
            return View();
        }

        // ==========================================================
        // 3. XỬ LÝ LƯU MÃ KHUYẾN MÃI MỚI (POST)
        // ==========================================================
        [HttpPost]
        public IActionResult Create(Voucher model)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Kiểm tra xem mã này đã bị trùng chưa
                    string checkSql = "SELECT COUNT(*) FROM Vouchers WHERE code = @code";
                    using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@code", model.code.ToUpper());
                        if ((int)checkCmd.ExecuteScalar() > 0)
                        {
                            TempData["ErrorMessage"] = "Mã khuyến mãi này đã tồn tại! Vui lòng nhập mã khác.";
                            return View(model);
                        }
                    }

                    // Nếu chưa trùng thì lưu vào Database
                    string sql = "INSERT INTO Vouchers (code, discount_amount, min_order_value, expiration_date, is_active) VALUES (@code, @discount, @min, @exp, 1)";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@code", model.code.ToUpper()); // In hoa mã code
                        cmd.Parameters.AddWithValue("@discount", model.discount_amount);
                        cmd.Parameters.AddWithValue("@min", model.min_order_value);
                        cmd.Parameters.AddWithValue("@exp", model.expiration_date);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = $"Đã tạo mã [{model.code.ToUpper()}] thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi lưu: " + ex.Message;
                return View(model);
            }

            return RedirectToAction("Index");
        }

        // ==========================================================
        // 4. HIỂN THỊ FORM SỬA (GET)
        // ==========================================================
        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            Voucher voucher = new Voucher();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "SELECT * FROM Vouchers WHERE voucher_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                voucher.voucher_id = Convert.ToInt32(reader["voucher_id"]);
                                voucher.code = reader["code"].ToString();
                                voucher.discount_amount = Convert.ToDecimal(reader["discount_amount"]);
                                voucher.min_order_value = Convert.ToDecimal(reader["min_order_value"]);
                                voucher.expiration_date = Convert.ToDateTime(reader["expiration_date"]);
                            }
                            else
                            {
                                TempData["ErrorMessage"] = "Không tìm thấy mã khuyến mãi!";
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

            return View(voucher);
        }

        // ==========================================================
        // 5. LƯU THÔNG TIN ĐÃ SỬA (POST)
        // ==========================================================
        [HttpPost]
        public IActionResult Edit(Voucher model)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "UPDATE Vouchers SET code = @code, discount_amount = @discount, min_order_value = @min, expiration_date = @exp WHERE voucher_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@code", model.code.ToUpper());
                        cmd.Parameters.AddWithValue("@discount", model.discount_amount);
                        cmd.Parameters.AddWithValue("@min", model.min_order_value);
                        cmd.Parameters.AddWithValue("@exp", model.expiration_date);
                        cmd.Parameters.AddWithValue("@id", model.voucher_id);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = "Đã cập nhật mã khuyến mãi thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi cập nhật: " + ex.Message;
                return View(model);
            }

            return RedirectToAction("Index");
        }

        // ==========================================================
        // 6. KHÓA / MỞ KHÓA MÃ GIẢM GIÁ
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
                    string sql = "UPDATE Vouchers SET is_active = @status WHERE voucher_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@status", newStatus);
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = newStatus ? "Đã Kích hoạt mã giảm giá!" : "Đã Tạm dừng mã giảm giá!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi thay đổi trạng thái: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ==========================================================
        // 7. XÓA MÃ GIẢM GIÁ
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
                    string sql = "DELETE FROM Vouchers WHERE voucher_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = "Đã xóa mã giảm giá thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Không thể xóa: " + ex.Message;
            }

            return RedirectToAction("Index");
        }
    }
}