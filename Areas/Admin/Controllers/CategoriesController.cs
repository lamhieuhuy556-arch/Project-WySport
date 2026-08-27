using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WySport.Models;
using System.IO;

namespace WySport.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class CategoriesController : Controller
    {
        private readonly IConfiguration _configuration;

        public CategoriesController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ==========================================================
        // 1. HIỂN THỊ DANH SÁCH DANH MỤC
        // ==========================================================
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            List<Category> categoryList = new List<Category>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT * FROM Categories ORDER BY category_id DESC";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            categoryList.Add(new Category
                            {
                                category_id = Convert.ToInt32(reader["category_id"]),
                                category_name = reader["category_name"].ToString(),
                                description = reader["description"].ToString(),
                                image_url = reader["image_url"].ToString()
                            });
                        }
                    }
                }
            }
            return View(categoryList);
        }

        // ==========================================================
        // 2. HIỂN THỊ FORM THÊM MỚI
        // ==========================================================
        [HttpGet]
        public IActionResult Create()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });
            return View();
        }

        // ==========================================================
        // 3. XỬ LÝ LƯU THÊM MỚI (Có Upload Hình)
        // ==========================================================
        [HttpPost]
        public IActionResult Create(Category model, IFormFile ImageFile)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            if (ImageFile != null && ImageFile.Length > 0)
            {
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "categories");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                string fileName = DateTime.Now.Ticks.ToString() + "_" + ImageFile.FileName;
                string filePath = Path.Combine(uploadDir, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    ImageFile.CopyTo(fileStream);
                }
                model.image_url = "/images/categories/" + fileName;
            }

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "INSERT INTO Categories (category_name, description, image_url) VALUES (@name, @desc, @img)";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@name", model.category_name);
                    cmd.Parameters.AddWithValue("@desc", string.IsNullOrEmpty(model.description) ? DBNull.Value : model.description);
                    cmd.Parameters.AddWithValue("@img", string.IsNullOrEmpty(model.image_url) ? DBNull.Value : model.image_url);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["SuccessMessage"] = "Đã thêm danh mục [" + model.category_name + "] thành công!";
            return RedirectToAction("Index");
        }

        // ==========================================================
        // 4. HIỂN THỊ FORM SỬA (Lôi dữ liệu cũ lên)
        // ==========================================================
        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            Category category = new Category();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT * FROM Categories WHERE category_id = @id";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            category.category_id = Convert.ToInt32(reader["category_id"]);
                            category.category_name = reader["category_name"].ToString();
                            category.description = reader["description"].ToString();
                            category.image_url = reader["image_url"].ToString();
                        }
                        else
                        {
                            TempData["ErrorMessage"] = "Không tìm thấy danh mục này!";
                            return RedirectToAction("Index");
                        }
                    }
                }
            }
            return View(category);
        }

        // ==========================================================
        // 5. XỬ LÝ LƯU CẬP NHẬT
        // ==========================================================
        [HttpPost]
        public IActionResult Edit(Category model, IFormFile ImageFile)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            if (ImageFile != null && ImageFile.Length > 0)
            {
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "categories");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                string fileName = DateTime.Now.Ticks.ToString() + "_" + ImageFile.FileName;
                string filePath = Path.Combine(uploadDir, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    ImageFile.CopyTo(fileStream);
                }
                model.image_url = "/images/categories/" + fileName;
            }

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "UPDATE Categories SET category_name = @name, description = @desc, image_url = @img WHERE category_id = @id";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", model.category_id);
                    cmd.Parameters.AddWithValue("@name", model.category_name);
                    cmd.Parameters.AddWithValue("@desc", string.IsNullOrEmpty(model.description) ? DBNull.Value : model.description);
                    cmd.Parameters.AddWithValue("@img", string.IsNullOrEmpty(model.image_url) ? DBNull.Value : model.image_url);

                    cmd.ExecuteNonQuery();
                }
            }

            TempData["SuccessMessage"] = "Đã cập nhật danh mục [" + model.category_name + "] thành công!";
            return RedirectToAction("Index");
        }

        // ==========================================================
        // 6. XÓA DANH MỤC
        // ==========================================================
        public IActionResult Delete(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "DELETE FROM Categories WHERE category_id = @id";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["SuccessMessage"] = "Đã xóa danh mục thành công!";
            return RedirectToAction("Index");
        }
    }
}