using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using WySport.Models;

namespace WySport.Controllers
{
    public class AdminController : Controller
    {
        private readonly IConfiguration _configuration;

        public AdminController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin";
        }

        // ==========================================
        // 1. TRANG QUẢN LÝ ĐƠN HÀNG
        // ==========================================
        public IActionResult Orders()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            List<OrderViewModel> allOrders = new List<OrderViewModel>();
            string connStr = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT * FROM Orders ORDER BY created_at DESC";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            allOrders.Add(new OrderViewModel
                            {
                                order_id = Convert.ToInt32(reader["order_id"]),
                                total_amount = Convert.ToDecimal(reader["total_amount"]),
                                order_status = reader["order_status"].ToString(),
                                created_at = Convert.ToDateTime(reader["created_at"]),
                                shipping_address = reader["shipping_address"].ToString(),
                                cancel_reason = reader["cancel_reason"] != DBNull.Value ? reader["cancel_reason"].ToString() : ""
                            });
                        }
                    }
                }
            }
            return View(allOrders);
        }

        // ==========================================
        // 2. XỬ LÝ DUYỆT / CẬP NHẬT TRẠNG THÁI ĐƠN HÀNG
        // ==========================================
        [HttpPost]
        public IActionResult UpdateStatus(int orderId, string newStatus)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            string connStr = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string sql = "UPDATE Orders SET order_status = @status";
                if (newStatus == "Chờ xử lý")
                {
                    sql += ", cancel_reason = NULL"; // Xóa lý do nếu Admin từ chối hủy
                }
                sql += " WHERE order_id = @orderId";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@status", newStatus);
                    cmd.Parameters.AddWithValue("@orderId", orderId);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["SuccessMessage"] = $"Đã cập nhật đơn hàng #{orderId} thành: {newStatus}";
            return RedirectToAction("Orders"); // Cập nhật xong quay lại trang Orders
        }
    }
}