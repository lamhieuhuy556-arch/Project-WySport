using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace WySport.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ReportsController : Controller
    {
        private readonly IConfiguration _configuration;

        public ReportsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            int currentYear = DateTime.Now.Year;

            // Mảng chứa doanh thu 12 tháng (mặc định là 0)
            decimal[] monthlyRevenues = new decimal[12];

            // Các con số tổng quan
            ViewBag.TotalRevenue = 0m;
            ViewBag.TotalOrders = 0;
            ViewBag.TotalProductsSold = 0;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // 1. TÍNH DOANH THU TỪNG THÁNG TRONG NĂM NAY (Chỉ tính đơn 'Hoàn thành')
                    string sqlChart = @"
                        SELECT MONTH(created_at) AS Month, SUM(total_amount) AS Revenue
                        FROM Orders 
                        WHERE YEAR(created_at) = @year AND order_status = N'Hoàn thành'
                        GROUP BY MONTH(created_at)";

                    using (SqlCommand cmd = new SqlCommand(sqlChart, conn))
                    {
                        cmd.Parameters.AddWithValue("@year", currentYear);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int monthIndex = Convert.ToInt32(reader["Month"]) - 1; // Mảng bắt đầu từ 0
                                monthlyRevenues[monthIndex] = Convert.ToDecimal(reader["Revenue"]);
                            }
                        }
                    }

                    // 2. LẤY TỔNG QUAN TẤT CẢ (Để hiện các ô số liệu phía trên)
                    string sqlSummary = @"
                        SELECT 
                            (SELECT ISNULL(SUM(total_amount), 0) FROM Orders WHERE order_status = N'Hoàn thành') AS TotalRevenue,
                            (SELECT COUNT(*) FROM Orders) AS TotalOrders,
                            (SELECT ISNULL(SUM(quantity), 0) FROM Order_Items) AS TotalProductsSold";

                    using (SqlCommand cmd = new SqlCommand(sqlSummary, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                ViewBag.TotalRevenue = Convert.ToDecimal(reader["TotalRevenue"]);
                                ViewBag.TotalOrders = Convert.ToInt32(reader["TotalOrders"]);
                                ViewBag.TotalProductsSold = Convert.ToInt32(reader["TotalProductsSold"]);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi tải dữ liệu báo cáo: " + ex.Message;
            }

            // Truyền mảng 12 tháng ra ngoài View dưới dạng chuỗi nối nhau bằng dấu phẩy
            ViewBag.MonthlyData = string.Join(",", monthlyRevenues);
            ViewBag.CurrentYear = currentYear;

            return View();
        }
    }
}