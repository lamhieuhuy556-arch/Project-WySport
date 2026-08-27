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
    public class ReviewsController : Controller
    {
        private readonly IConfiguration _configuration;

        public ReviewsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ==========================================================
        // 1. HIỂN THỊ DANH SÁCH ĐÁNH GIÁ
        // ==========================================================
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            List<Review> reviewList = new List<Review>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    // Kết nối 3 bảng để lấy đủ thông tin
                    string sql = @"
                        SELECT 
                            r.review_id, r.rating, r.comment, r.created_at,
                            p.product_name, 
                            u.full_name AS customer_name
                        FROM Reviews r
                        LEFT JOIN Products p ON r.product_id = p.product_id
                        LEFT JOIN Users u ON r.user_id = u.user_id
                        ORDER BY r.created_at DESC";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                reviewList.Add(new Review
                                {
                                    review_id = Convert.ToInt32(reader["review_id"]),
                                    rating = reader["rating"] != DBNull.Value ? Convert.ToInt32(reader["rating"]) : 5,
                                    comment = reader["comment"] != DBNull.Value ? reader["comment"].ToString() : "",
                                    created_at = reader["created_at"] != DBNull.Value ? Convert.ToDateTime(reader["created_at"]) : DateTime.Now,
                                    product_name = reader["product_name"] != DBNull.Value ? reader["product_name"].ToString() : "Sản phẩm không rõ",
                                    customer_name = reader["customer_name"] != DBNull.Value ? reader["customer_name"].ToString() : "Khách ẩn danh"
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi tải danh sách đánh giá: " + ex.Message;
            }

            return View(reviewList);
        }

        // ==========================================================
        // 2. XÓA ĐÁNH GIÁ (SPAM, CHỬI BẬY...)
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
                    string sql = "DELETE FROM Reviews WHERE review_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = "Đã xóa đánh giá thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Không thể xóa: " + ex.Message;
            }

            return RedirectToAction("Index");
        }
    }
}