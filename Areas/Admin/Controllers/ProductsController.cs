using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WySport.Models;
using System.IO;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System;

namespace WySport.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ProductsController : Controller
    {
        private readonly IConfiguration _configuration;

        public ProductsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            List<Product> productList = new List<Product>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    SELECT p.product_id, p.product_name, p.category_id, p.brand_id, p.base_price, p.discount_price, p.description, p.created_at, p.image_url, 
                           c.category_name, 
                           b.brand_name 
                    FROM Products p
                    LEFT JOIN Categories c ON p.category_id = c.category_id
                    LEFT JOIN Brands b ON p.brand_id = b.brand_id
                    ORDER BY p.product_id DESC";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            productList.Add(new Product
                            {
                                product_id = Convert.ToInt32(reader["product_id"]),
                                product_name = reader["product_name"].ToString(),
                                category_id = reader["category_id"] != DBNull.Value ? Convert.ToInt32(reader["category_id"]) : 0,
                                brand_id = reader["brand_id"] != DBNull.Value ? Convert.ToInt32(reader["brand_id"]) : 0,
                                base_price = Convert.ToDecimal(reader["base_price"]),
                                discount_price = reader["discount_price"] != DBNull.Value ? Convert.ToDecimal(reader["discount_price"]) : 0,
                                description = reader["description"].ToString(),
                                image_url = reader["image_url"].ToString(),
                                category_name = reader["category_name"].ToString(),
                                brand_name = reader["brand_name"] != DBNull.Value ? reader["brand_name"].ToString() : "N/A"
                            });
                        }
                    }
                }
            }
            return View(productList);
        }

        // ==========================================
        // THÊM SẢN PHẨM MỚI (ĐÃ FIX LỖI VÀ THÊM BẪY LỖI)
        // ==========================================
        [HttpGet]
        public IActionResult Create()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            List<Category> categories = new List<Category>();
            List<Brand> brands = new List<Brand>();

            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sqlCat = "SELECT category_id, category_name FROM Categories ORDER BY category_name";
                using (SqlCommand cmd = new SqlCommand(sqlCat, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            categories.Add(new Category { category_id = Convert.ToInt32(reader["category_id"]), category_name = reader["category_name"].ToString() });
                        }
                    }
                }

                string sqlBrand = "SELECT brand_id, brand_name FROM Brands ORDER BY brand_name";
                using (SqlCommand cmdBrand = new SqlCommand(sqlBrand, conn))
                {
                    using (SqlDataReader readerBrand = cmdBrand.ExecuteReader())
                    {
                        while (readerBrand.Read())
                        {
                            brands.Add(new Brand { brand_id = Convert.ToInt32(readerBrand["brand_id"]), brand_name = readerBrand["brand_name"].ToString() });
                        }
                    }
                }
            }
            ViewBag.CategoryList = categories;
            ViewBag.BrandList = brands;
            return View();
        }

        [HttpPost]
        public IActionResult Create(Product model, IFormFile ImageFile, List<IFormFile> GalleryFiles)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            try
            {
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                if (ImageFile != null && ImageFile.Length > 0)
                {
                    string fileName = DateTime.Now.Ticks.ToString() + "_main_" + ImageFile.FileName;
                    string filePath = Path.Combine(uploadDir, fileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create)) { ImageFile.CopyTo(fileStream); }
                    model.image_url = "/images/products/" + fileName;
                }

                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                int newProductId = 0;

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"
                        INSERT INTO Products (product_name, category_id, brand_id, base_price, discount_price, description, image_url, created_at) 
                        OUTPUT INSERTED.product_id
                        VALUES (@name, @cat, @brand, @price, @discount, @desc, @img, GETDATE())";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", string.IsNullOrEmpty(model.product_name) ? (object)DBNull.Value : model.product_name);
                        cmd.Parameters.AddWithValue("@cat", model.category_id);
                        cmd.Parameters.AddWithValue("@brand", model.brand_id == 0 ? (object)DBNull.Value : model.brand_id);
                        cmd.Parameters.AddWithValue("@price", model.base_price);
                        cmd.Parameters.AddWithValue("@discount", model.discount_price);
                        cmd.Parameters.AddWithValue("@desc", string.IsNullOrEmpty(model.description) ? DBNull.Value : model.description);
                        cmd.Parameters.AddWithValue("@img", string.IsNullOrEmpty(model.image_url) ? DBNull.Value : model.image_url);

                        object result = cmd.ExecuteScalar();
                        if (result != null)
                        {
                            newProductId = Convert.ToInt32(result);
                        }
                    }

                    if (GalleryFiles != null && GalleryFiles.Count > 0 && newProductId > 0)
                    {
                        string sqlGallery = "INSERT INTO Product_Images (product_id, image_url) VALUES (@pId, @imgUrl)";
                        foreach (var file in GalleryFiles)
                        {
                            if (file.Length > 0)
                            {
                                string galFileName = DateTime.Now.Ticks.ToString() + "_gal_" + file.FileName;
                                string galFilePath = Path.Combine(uploadDir, galFileName);
                                using (var fileStream = new FileStream(galFilePath, FileMode.Create)) { file.CopyTo(fileStream); }

                                using (SqlCommand cmdGal = new SqlCommand(sqlGallery, conn))
                                {
                                    cmdGal.Parameters.AddWithValue("@pId", newProductId);
                                    cmdGal.Parameters.AddWithValue("@imgUrl", "/images/products/" + galFileName);
                                    cmdGal.ExecuteNonQuery();
                                }
                            }
                        }
                    }
                }

                TempData["SuccessMessage"] = "Đã thêm sản phẩm [" + model.product_name + "] thành công!";
                return RedirectToAction("Index");
            }
            catch (SqlException ex)
            {
                TempData["ErrorMessage"] = "Lỗi SQL Server từ chối dữ liệu: " + ex.Message;
                return RedirectToAction("Create");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi hệ thống: " + ex.Message;
                return RedirectToAction("Create");
            }
        }

        // ==========================================
        // SỬA SẢN PHẨM
        // ==========================================
        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            List<Category> categories = new List<Category>();
            List<Brand> brands = new List<Brand>();
            Product product = new Product();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                // Lấy Categories
                string sqlCat = "SELECT category_id, category_name FROM Categories ORDER BY category_name";
                using (SqlCommand cmdCat = new SqlCommand(sqlCat, conn))
                {
                    using (SqlDataReader readerCat = cmdCat.ExecuteReader())
                    {
                        while (readerCat.Read())
                        {
                            categories.Add(new Category { category_id = Convert.ToInt32(readerCat["category_id"]), category_name = readerCat["category_name"].ToString() });
                        }
                    }
                }
                ViewBag.CategoryList = categories;

                // Lấy Brands (Đã bổ sung để tránh lỗi)
                string sqlBrand = "SELECT brand_id, brand_name FROM Brands ORDER BY brand_name";
                using (SqlCommand cmdBrand = new SqlCommand(sqlBrand, conn))
                {
                    using (SqlDataReader readerBrand = cmdBrand.ExecuteReader())
                    {
                        while (readerBrand.Read())
                        {
                            brands.Add(new Brand { brand_id = Convert.ToInt32(readerBrand["brand_id"]), brand_name = readerBrand["brand_name"].ToString() });
                        }
                    }
                }
                ViewBag.BrandList = brands;

                // Lấy thông tin Sản phẩm
                string sqlProd = "SELECT * FROM Products WHERE product_id = @id";
                using (SqlCommand cmdProd = new SqlCommand(sqlProd, conn))
                {
                    cmdProd.Parameters.AddWithValue("@id", id);
                    using (SqlDataReader readerProd = cmdProd.ExecuteReader())
                    {
                        if (readerProd.Read())
                        {
                            product.product_id = Convert.ToInt32(readerProd["product_id"]);
                            product.product_name = readerProd["product_name"].ToString();
                            product.category_id = readerProd["category_id"] != DBNull.Value ? Convert.ToInt32(readerProd["category_id"]) : 0;
                            product.brand_id = readerProd["brand_id"] != DBNull.Value ? Convert.ToInt32(readerProd["brand_id"]) : 0;
                            product.base_price = Convert.ToDecimal(readerProd["base_price"]);
                            product.discount_price = readerProd["discount_price"] != DBNull.Value ? Convert.ToDecimal(readerProd["discount_price"]) : 0;
                            product.description = readerProd["description"].ToString();
                            product.image_url = readerProd["image_url"].ToString();
                        }
                        else
                        {
                            TempData["ErrorMessage"] = "Không tìm thấy sản phẩm này!";
                            return RedirectToAction("Index");
                        }
                    }
                }

                // Lấy thư viện ảnh
                product.GalleryImages = new List<string>();
                string sqlGal = "SELECT image_url FROM Product_Images WHERE product_id = @id";
                using (SqlCommand cmdGal = new SqlCommand(sqlGal, conn))
                {
                    cmdGal.Parameters.AddWithValue("@id", id);
                    using (SqlDataReader readerGal = cmdGal.ExecuteReader())
                    {
                        while (readerGal.Read()) { product.GalleryImages.Add(readerGal["image_url"].ToString()); }
                    }
                }
            }
            return View(product);
        }

        [HttpPost]
        public IActionResult Edit(Product model, IFormFile ImageFile, List<IFormFile> GalleryFiles)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            try
            {
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                if (ImageFile != null && ImageFile.Length > 0)
                {
                    string fileName = DateTime.Now.Ticks.ToString() + "_main_" + ImageFile.FileName;
                    string filePath = Path.Combine(uploadDir, fileName);
                    using (var fileStream = new FileStream(filePath, FileMode.Create)) { ImageFile.CopyTo(fileStream); }
                    model.image_url = "/images/products/" + fileName;
                }

                string connectionString = _configuration.GetConnectionString("DefaultConnection");

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"
                        UPDATE Products 
                        SET product_name = @name, category_id = @cat, brand_id = @brand, base_price = @price, discount_price = @discount, description = @desc, image_url = COALESCE(@img, image_url) 
                        WHERE product_id = @id";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", model.product_id);
                        cmd.Parameters.AddWithValue("@name", string.IsNullOrEmpty(model.product_name) ? (object)DBNull.Value : model.product_name);
                        cmd.Parameters.AddWithValue("@cat", model.category_id);
                        cmd.Parameters.AddWithValue("@brand", model.brand_id == 0 ? (object)DBNull.Value : model.brand_id);
                        cmd.Parameters.AddWithValue("@price", model.base_price);
                        cmd.Parameters.AddWithValue("@discount", model.discount_price);
                        cmd.Parameters.AddWithValue("@desc", string.IsNullOrEmpty(model.description) ? DBNull.Value : model.description);
                        cmd.Parameters.AddWithValue("@img", string.IsNullOrEmpty(model.image_url) ? DBNull.Value : model.image_url);

                        cmd.ExecuteNonQuery();
                    }

                    if (GalleryFiles != null && GalleryFiles.Count > 0)
                    {
                        string sqlGallery = "INSERT INTO Product_Images (product_id, image_url) VALUES (@pId, @imgUrl)";
                        foreach (var file in GalleryFiles)
                        {
                            if (file.Length > 0)
                            {
                                string galFileName = DateTime.Now.Ticks.ToString() + "_gal_" + file.FileName;
                                string galFilePath = Path.Combine(uploadDir, galFileName);
                                using (var fileStream = new FileStream(galFilePath, FileMode.Create)) { file.CopyTo(fileStream); }

                                using (SqlCommand cmdGal = new SqlCommand(sqlGallery, conn))
                                {
                                    cmdGal.Parameters.AddWithValue("@pId", model.product_id);
                                    cmdGal.Parameters.AddWithValue("@imgUrl", "/images/products/" + galFileName);
                                    cmdGal.ExecuteNonQuery();
                                }
                            }
                        }
                    }
                }
                TempData["SuccessMessage"] = "Đã cập nhật sản phẩm [" + model.product_name + "] thành công!";
                return RedirectToAction("Index");
            }
            catch (SqlException ex)
            {
                TempData["ErrorMessage"] = "Lỗi SQL Server từ chối dữ liệu: " + ex.Message;
                return RedirectToAction("Edit", new { id = model.product_id });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi hệ thống: " + ex.Message;
                return RedirectToAction("Edit", new { id = model.product_id });
            }
        }

        // ==========================================
        // XÓA SẢN PHẨM
        // ==========================================
        public IActionResult Delete(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "DELETE FROM Products WHERE product_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = "Đã xóa sản phẩm thành công!";
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                {
                    TempData["ErrorMessage"] = "Không thể xóa! Sản phẩm này đã phát sinh đơn hàng. Bạn có thể cập nhật sản phẩm để đổi tên hoặc xóa các phân loại thay thế.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Lỗi CSDL: " + ex.Message;
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi hệ thống: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ==========================================
        // QUẢN LÝ BIẾN THỂ
        // ==========================================
        [HttpGet]
        public IActionResult Variants(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            ViewBag.ProductId = id;
            List<ProductVariant> variants = new List<ProductVariant>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sqlName = "SELECT product_name FROM Products WHERE product_id = @id";
                using (SqlCommand cmdName = new SqlCommand(sqlName, conn))
                {
                    cmdName.Parameters.AddWithValue("@id", id);
                    var result = cmdName.ExecuteScalar();
                    ViewBag.ProductName = result != null ? result.ToString() : "Sản phẩm";
                }

                string sql = "SELECT * FROM Product_Variants WHERE product_id = @id ORDER BY color, size";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            variants.Add(new ProductVariant
                            {
                                variant_id = Convert.ToInt32(reader["variant_id"]),
                                product_id = Convert.ToInt32(reader["product_id"]),
                                sku = reader["sku"] != DBNull.Value ? reader["sku"].ToString() : "",
                                size = reader["size"] != DBNull.Value ? reader["size"].ToString() : "",
                                color = reader["color"] != DBNull.Value ? reader["color"].ToString() : "",
                                stock_quantity = Convert.ToInt32(reader["stock_quantity"]),
                                image_url = reader["image_url"] != DBNull.Value ? reader["image_url"].ToString() : ""
                            });
                        }
                    }
                }
            }
            return View(variants);
        }

        [HttpPost]
        public IActionResult AddVariant(int product_id, string sku, string size, string color, int stock_quantity, IFormFile VariantImage)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string finalSku = string.IsNullOrEmpty(sku) ? $"SKU-{product_id}-{DateTime.Now.ToString("mmss")}" : sku;
            string imgUrl = null;

            if (VariantImage != null && VariantImage.Length > 0)
            {
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "variants");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                string fileName = DateTime.Now.Ticks.ToString() + "_" + VariantImage.FileName;
                string filePath = Path.Combine(uploadDir, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create)) { VariantImage.CopyTo(fileStream); }
                imgUrl = "/images/variants/" + fileName;
            }

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "INSERT INTO Product_Variants (product_id, sku, size, color, stock_quantity, image_url) VALUES (@pId, @sku, @size, @color, @stock, @img)";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@pId", product_id);
                    cmd.Parameters.AddWithValue("@sku", finalSku);
                    cmd.Parameters.AddWithValue("@size", string.IsNullOrEmpty(size) ? (object)DBNull.Value : size);
                    cmd.Parameters.AddWithValue("@color", string.IsNullOrEmpty(color) ? (object)DBNull.Value : color);
                    cmd.Parameters.AddWithValue("@stock", stock_quantity);
                    cmd.Parameters.AddWithValue("@img", string.IsNullOrEmpty(imgUrl) ? (object)DBNull.Value : imgUrl);
                    cmd.ExecuteNonQuery();
                }
            }
            TempData["SuccessMessage"] = $"Đã thêm phân loại thành công!";
            return RedirectToAction("Variants", new { id = product_id });
        }

        [HttpPost]
        public IActionResult EditVariant(int variant_id, int product_id, string sku, string size, string color, int stock_quantity, IFormFile VariantImage)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            string imgUrl = null;

            if (VariantImage != null && VariantImage.Length > 0)
            {
                string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "variants");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                string fileName = DateTime.Now.Ticks.ToString() + "_" + VariantImage.FileName;
                string filePath = Path.Combine(uploadDir, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create)) { VariantImage.CopyTo(fileStream); }
                imgUrl = "/images/variants/" + fileName;
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "";
                if (imgUrl != null)
                {
                    sql = "UPDATE Product_Variants SET sku = @sku, size = @size, color = @color, stock_quantity = @stock, image_url = @img WHERE variant_id = @vId";
                }
                else
                {
                    sql = "UPDATE Product_Variants SET sku = @sku, size = @size, color = @color, stock_quantity = @stock WHERE variant_id = @vId";
                }

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@vId", variant_id);
                    cmd.Parameters.AddWithValue("@sku", string.IsNullOrEmpty(sku) ? (object)DBNull.Value : sku);
                    cmd.Parameters.AddWithValue("@size", string.IsNullOrEmpty(size) ? (object)DBNull.Value : size);
                    cmd.Parameters.AddWithValue("@color", string.IsNullOrEmpty(color) ? (object)DBNull.Value : color);
                    cmd.Parameters.AddWithValue("@stock", stock_quantity);
                    if (imgUrl != null) cmd.Parameters.AddWithValue("@img", imgUrl);

                    cmd.ExecuteNonQuery();
                }
            }
            TempData["SuccessMessage"] = "Đã cập nhật phân loại thành công!";
            return RedirectToAction("Variants", new { id = product_id });
        }

        [HttpPost]
        public IActionResult DeleteVariant(int variant_id, int product_id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "DELETE FROM Product_Variants WHERE variant_id = @vId";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@vId", variant_id);
                        cmd.ExecuteNonQuery();
                    }
                }
                TempData["SuccessMessage"] = "Đã xóa biến thể thành công!";
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "Không thể xóa vì biến thể này đã có người đặt mua (Lỗi khóa ngoại) !";
            }
            return RedirectToAction("Variants", new { id = product_id });
        }

        // ==========================================
        // XÓA ẢNH
        // ==========================================
        [HttpPost]
        public IActionResult DeleteMainImage(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return Json(new { success = false });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "UPDATE Products SET image_url = NULL WHERE product_id = @id";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
            return Json(new { success = true });
        }

        [HttpPost]
        public IActionResult DeleteGalleryImage(int productId, string imageUrl)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return Json(new { success = false });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "DELETE FROM Product_Images WHERE product_id = @pId AND image_url = @imgUrl";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@pId", productId);
                    cmd.Parameters.AddWithValue("@imgUrl", imageUrl);
                    cmd.ExecuteNonQuery();
                }
            }
            return Json(new { success = true });
        }
    }
}