using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using WySport.Models;

namespace WySport.Controllers
{
    public class HomeController : Controller
    {
        private readonly IConfiguration _configuration;

        public HomeController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            List<Product> products = new List<Product>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // ==========================================================
                    // 1. LẤY BANNER TỪ DATABASE HIỂN THỊ LÊN TRANG CHỦ
                    // ==========================================================
                    string sqlBanner = "SELECT TOP 1 image_url, target_link FROM Banners WHERE is_active = 1 ORDER BY banner_id DESC";
                    using (SqlCommand cmdBanner = new SqlCommand(sqlBanner, conn))
                    {
                        using (SqlDataReader readerBanner = cmdBanner.ExecuteReader())
                        {
                            if (readerBanner.Read())
                            {
                                ViewBag.BannerImage = readerBanner["image_url"].ToString();
                                ViewBag.BannerLink = readerBanner["target_link"] != DBNull.Value ? readerBanner["target_link"].ToString() : "#";
                            }
                        }
                    }

                    // ==========================================================
                    // 2. LẤY 8 SẢN PHẨM MỚI NHẤT (Đã bổ sung discount_price)
                    // ==========================================================
                    string sql = @"
                        SELECT TOP 8 p.product_id, p.product_name, p.base_price, p.discount_price, c.category_name, p.image_url 
                        FROM Products p
                        LEFT JOIN Categories c ON p.category_id = c.category_id
                        ORDER BY p.created_at DESC";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                products.Add(new Product
                                {
                                    product_id = Convert.ToInt32(reader["product_id"]),
                                    product_name = reader["product_name"].ToString(),
                                    base_price = Convert.ToDecimal(reader["base_price"]),
                                    // Bổ sung lấy giá giảm để hiện thị dán nhãn sale
                                    discount_price = reader["discount_price"] != DBNull.Value ? Convert.ToDecimal(reader["discount_price"]) : 0,
                                    category_name = reader["category_name"] != DBNull.Value ? reader["category_name"].ToString() : "Khác",
                                    image_url = reader["image_url"] != DBNull.Value ? reader["image_url"].ToString() : "https://via.placeholder.com/200?text=No+Image"
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Lỗi kết nối CSDL: " + ex.Message;
            }

            return View(products);
        }

        // ==========================================================
        // TRANG VỀ CHÚNG TÔI
        // ==========================================================
        public IActionResult About()
        {
            return View();
        }

        // ==========================================================
        // TRANG KHUYẾN MÃI
        // ==========================================================
        public IActionResult Promotions()
        {
            return View();
        }

        // ==========================================================
        // TRANG LIÊN HỆ
        // ==========================================================
        public IActionResult Contact()
        {
            return View();
        }

        // ==========================================================
        // CÁC TRANG CHÍNH SÁCH DÀNH CHO FOOTER
        // ==========================================================
        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult ReturnPolicy()
        {
            return View();
        }

        public IActionResult Terms()
        {
            return View();
        }
    }
}