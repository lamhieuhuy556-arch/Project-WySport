using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Hosting;
using WySport.Models;

namespace WySport.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ContentsController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _webHostEnvironment;

        // Hàm khởi tạo
        public ContentsController(IConfiguration configuration, IWebHostEnvironment webHostEnvironment)
        {
            _configuration = configuration;
            _webHostEnvironment = webHostEnvironment;
        }

        // ==========================================================
        // 1. HIỂN THỊ DANH SÁCH BÀI VIẾT
        // ==========================================================
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            List<Article> articleList = new List<Article>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "SELECT * FROM Articles ORDER BY created_at DESC";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                articleList.Add(new Article
                                {
                                    article_id = Convert.ToInt32(reader["article_id"]),
                                    title = reader["title"].ToString(),
                                    content = reader["content"].ToString(),
                                    image_url = reader["image_url"].ToString(),
                                    created_at = Convert.ToDateTime(reader["created_at"]),
                                    is_active = Convert.ToBoolean(reader["is_active"])
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi tải bài viết: " + ex.Message;
            }

            return View(articleList);
        }

        // ==========================================================
        // 2. FORM ĐĂNG BÀI MỚI (GET)
        // ==========================================================
        [HttpGet]
        public IActionResult Create()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });
            return View();
        }

        // ==========================================================
        // 3. XỬ LÝ UPLOAD ẢNH VÀ LƯU BÀI VIẾT (POST)
        // ==========================================================
        [HttpPost]
        public IActionResult Create(Article model, IFormFile imageFile)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            try
            {
                // -- XỬ LÝ LƯU FILE ẢNH --
                if (imageFile != null && imageFile.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "articles");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + imageFile.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        imageFile.CopyTo(fileStream);
                    }
                    model.image_url = "/uploads/articles/" + uniqueFileName;
                }
                else
                {
                    model.image_url = "/images/no-image.jpg";
                }

                // -- LƯU VÀO DATABASE --
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "INSERT INTO Articles (title, content, image_url, is_active) VALUES (@title, @content, @image, 1)";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@title", model.title);
                        cmd.Parameters.AddWithValue("@content", model.content);
                        cmd.Parameters.AddWithValue("@image", model.image_url);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = "Đăng bài viết và tải ảnh lên thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi lưu bài: " + ex.Message;
                return View(model);
            }
        }

        // ==========================================================
        // 4. ẨN/HIỆN BÀI VIẾT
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
                    string sql = "UPDATE Articles SET is_active = @status WHERE article_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@status", newStatus);
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = newStatus ? "Đã HIỆN bài viết!" : "Đã ẨN bài viết!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi đổi trạng thái: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ==========================================================
        // 5. FORM SỬA BÀI VIẾT (GET)
        // ==========================================================
        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            Article article = new Article();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "SELECT * FROM Articles WHERE article_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                article.article_id = Convert.ToInt32(reader["article_id"]);
                                article.title = reader["title"].ToString();
                                article.content = reader["content"].ToString();
                                article.image_url = reader["image_url"].ToString();
                            }
                            else
                            {
                                TempData["ErrorMessage"] = "Không tìm thấy bài viết!";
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
            return View(article);
        }

        // ==========================================================
        // 6. XỬ LÝ LƯU BÀI VIẾT ĐÃ SỬA (POST)
        // ==========================================================
        [HttpPost]
        public IActionResult Edit(Article model, IFormFile imageFile)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            try
            {
                // Nếu Admin up ảnh mới thì xử lý lưu ảnh
                if (imageFile != null && imageFile.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "articles");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + imageFile.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        imageFile.CopyTo(fileStream);
                    }
                    model.image_url = "/uploads/articles/" + uniqueFileName;
                }

                // Cập nhật Database
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "UPDATE Articles SET title = @title, content = @content, image_url = @image WHERE article_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@title", model.title);
                        cmd.Parameters.AddWithValue("@content", model.content);
                        cmd.Parameters.AddWithValue("@image", model.image_url);
                        cmd.Parameters.AddWithValue("@id", model.article_id);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = "Cập nhật bài viết thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi cập nhật: " + ex.Message;
                return View(model);
            }
        }

        // ==========================================================
        // 7. XÓA BÀI VIẾT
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
                    string sql = "DELETE FROM Articles WHERE article_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = "Đã xóa bài viết thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Không thể xóa: " + ex.Message;
            }

            return RedirectToAction("Index");
        }
    }
}