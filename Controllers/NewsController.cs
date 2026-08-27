using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using WySport.Models;

namespace WySport.Controllers // Lưu ý không có chữ .Areas.Admin
{
    public class NewsController : Controller
    {
        private readonly IConfiguration _configuration;

        public NewsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // 1. HIỂN THỊ DANH SÁCH BÀI VIẾT (Trang chủ Tin tức)
        public IActionResult Index()
        {
            List<Article> articles = new List<Article>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                // Chỉ lấy bài viết đang bật (is_active = 1), sắp xếp mới nhất lên đầu
                string sql = "SELECT * FROM Articles WHERE is_active = 1 ORDER BY created_at DESC";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            articles.Add(new Article
                            {
                                article_id = Convert.ToInt32(reader["article_id"]),
                                title = reader["title"].ToString(),
                                content = reader["content"].ToString(),
                                image_url = reader["image_url"].ToString(),
                                created_at = Convert.ToDateTime(reader["created_at"])
                            });
                        }
                    }
                }
            }
            return View(articles);
        }

        // 2. XEM CHI TIẾT 1 BÀI VIẾT KHI KHÁCH CLICK VÀO
        public IActionResult Details(int id)
        {
            Article article = null;
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT * FROM Articles WHERE article_id = @id AND is_active = 1";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            article = new Article
                            {
                                article_id = Convert.ToInt32(reader["article_id"]),
                                title = reader["title"].ToString(),
                                content = reader["content"].ToString(),
                                image_url = reader["image_url"].ToString(),
                                created_at = Convert.ToDateTime(reader["created_at"])
                            };
                        }
                    }
                }
            }

            // Nếu không tìm thấy hoặc bài đã bị ẩn thì quay lại danh sách
            if (article == null) return RedirectToAction("Index");

            return View(article);
        }
    }
}