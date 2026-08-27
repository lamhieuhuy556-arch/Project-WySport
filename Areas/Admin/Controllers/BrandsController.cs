using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WySport.Models;

namespace WySport.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class BrandsController : Controller
    {
        private readonly IConfiguration _configuration;

        public BrandsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ==========================================================
        // 1. HIỂN THỊ DANH SÁCH THƯƠNG HIỆU
        // ==========================================================
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            List<Brand> brandList = new List<Brand>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT * FROM Brands ORDER BY brand_id DESC";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            brandList.Add(new Brand
                            {
                                brand_id = Convert.ToInt32(reader["brand_id"]),
                                brand_name = reader["brand_name"].ToString()
                                // Nếu database của bạn có cột logo_url thì mở comment dòng dưới:
                                // logo_url = reader["logo_url"] != DBNull.Value ? reader["logo_url"].ToString() : ""
                            });
                        }
                    }
                }
            }
            return View(brandList);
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
        // 3. XỬ LÝ LƯU THƯƠNG HIỆU MỚI VÀO DATABASE
        // ==========================================================
        [HttpPost]
        public IActionResult Create(Brand model)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "INSERT INTO Brands (brand_name) VALUES (@name)";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@name", model.brand_name);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["SuccessMessage"] = "Đã thêm thương hiệu [" + model.brand_name + "] thành công!";
            return RedirectToAction("Index");
        }

        // ==========================================================
        // 4. HIỂN THỊ FORM SỬA
        // ==========================================================
        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            Brand brand = new Brand();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT * FROM Brands WHERE brand_id = @id";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            brand.brand_id = Convert.ToInt32(reader["brand_id"]);
                            brand.brand_name = reader["brand_name"].ToString();
                        }
                        else
                        {
                            TempData["ErrorMessage"] = "Không tìm thấy thương hiệu!";
                            return RedirectToAction("Index");
                        }
                    }
                }
            }
            return View(brand);
        }

        // ==========================================================
        // 5. XỬ LÝ LƯU CẬP NHẬT
        // ==========================================================
        [HttpPost]
        public IActionResult Edit(Brand model)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "UPDATE Brands SET brand_name = @name WHERE brand_id = @id";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", model.brand_id);
                    cmd.Parameters.AddWithValue("@name", model.brand_name);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["SuccessMessage"] = "Đã cập nhật thương hiệu thành công!";
            return RedirectToAction("Index");
        }

        // ==========================================================
        // 6. XÓA THƯƠNG HIỆU
        // ==========================================================
        public IActionResult Delete(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "DELETE FROM Brands WHERE brand_id = @id";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["SuccessMessage"] = "Đã xóa thương hiệu thành công!";
            return RedirectToAction("Index");
        }
    }
}