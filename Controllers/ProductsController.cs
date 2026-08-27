using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using WySport.Models;

namespace WySport.Controllers
{
    public class ProductsController : Controller
    {
        private readonly IConfiguration _configuration;

        public ProductsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ==========================================================
        // 1. HIỂN THỊ SẢN PHẨM & TỰ ĐỘNG LỌC THEO BỘ MÔN VÀ THƯƠNG HIỆU
        // ==========================================================
        public IActionResult Index(string sport, int? categoryId, int? brandId, string price, string search)
        {
            List<Product> products = new List<Product>();
            List<Category> categories = new List<Category>();
            List<Brand> brands = new List<Brand>();

            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            string keyword = "";
            string sportTitle = "TẤT CẢ SẢN PHẨM";
            string brandNamesFilter = "";

            // PHÂN LOẠI CHÍNH XÁC 13 THƯƠNG HIỆU THEO BỘ MÔN
            if (!string.IsNullOrEmpty(sport))
            {
                if (sport.ToLower() == "bongda")
                {
                    keyword = "bóng đá"; sportTitle = "SẢN PHẨM BÓNG ĐÁ";
                    brandNamesFilter = "N'Adidas', N'Nike', N'Puma', N'Mizuno', N'Under Armour'";
                }
                else if (sport.ToLower() == "bongro")
                {
                    keyword = "bóng rổ"; sportTitle = "SẢN PHẨM BÓNG RỔ";
                    brandNamesFilter = "N'Adidas', N'Spalding', N'Nike', N'Under Armour'";
                }
                else if (sport.ToLower() == "caulong")
                {
                    keyword = "cầu lông"; sportTitle = "SẢN PHẨM CẦU LÔNG";
                    brandNamesFilter = "N'Yonex', N'Lining', N'Victor', N'Mizuno', N'Kawasaki', N'Apacs', N'Donex Pro', N'Kamito'";
                }
            }
            else
            {
                // Khi không chọn môn nào, hiện một số hãng tiêu biểu
                brandNamesFilter = "N'Adidas', N'Nike', N'Puma', N'Yonex', N'Lining', N'Mizuno', N'Under Armour'";
            }

            ViewBag.CurrentSport = sport;
            ViewBag.SportTitle = sportTitle;
            ViewBag.CurrentCategory = categoryId;
            ViewBag.CurrentBrand = brandId;
            ViewBag.CurrentPrice = price;
            ViewBag.CurrentSearch = search;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // --- LẤY DANH MỤC LỌC THEO BỘ MÔN ---
                    string sqlCat = "SELECT category_id, category_name FROM Categories";
                    if (!string.IsNullOrEmpty(keyword)) sqlCat += " WHERE LOWER(category_name) LIKE @keyword ORDER BY category_name";
                    else sqlCat += " ORDER BY category_name";

                    using (SqlCommand cmdCat = new SqlCommand(sqlCat, conn))
                    {
                        if (!string.IsNullOrEmpty(keyword)) cmdCat.Parameters.AddWithValue("@keyword", "%" + keyword + "%");
                        using (SqlDataReader readerCat = cmdCat.ExecuteReader())
                        {
                            while (readerCat.Read()) { categories.Add(new Category { category_id = Convert.ToInt32(readerCat["category_id"]), category_name = readerCat["category_name"].ToString() }); }
                        }
                    }
                    ViewBag.Categories = categories;

                    // --- LẤY THƯƠNG HIỆU LỌC THEO BỘ MÔN ---
                    if (!string.IsNullOrEmpty(brandNamesFilter))
                    {
                        string sqlBrands = $"SELECT brand_id, brand_name FROM Brands WHERE brand_name IN ({brandNamesFilter}) ORDER BY brand_name";
                        using (SqlCommand cmdBrands = new SqlCommand(sqlBrands, conn))
                        {
                            using (SqlDataReader readerBrands = cmdBrands.ExecuteReader())
                            {
                                while (readerBrands.Read()) { brands.Add(new Brand { brand_id = Convert.ToInt32(readerBrands["brand_id"]), brand_name = readerBrands["brand_name"].ToString() }); }
                            }
                        }
                    }
                    ViewBag.Brands = brands;

                    // --- LẤY VÀ LỌC SẢN PHẨM ---
                    string sql = @"
                        SELECT p.product_id, p.product_name, p.base_price, p.discount_price, c.category_name, p.image_url 
                        FROM Products p
                        LEFT JOIN Categories c ON p.category_id = c.category_id
                        WHERE 1=1";

                    if (!string.IsNullOrEmpty(keyword)) sql += " AND LOWER(c.category_name) LIKE @keyword";
                    if (categoryId.HasValue) sql += " AND p.category_id = @catId";
                    if (brandId.HasValue) sql += " AND p.brand_id = @brandId";
                    if (!string.IsNullOrEmpty(price))
                    {
                        if (price == "duoi500") sql += " AND p.base_price < 500000";
                        else if (price == "500den1000") sql += " AND p.base_price >= 500000 AND p.base_price <= 1000000";
                        else if (price == "tren1000") sql += " AND p.base_price > 1000000";
                    }
                    if (!string.IsNullOrEmpty(search)) sql += " AND LOWER(p.product_name) LIKE @search";

                    sql += " ORDER BY p.created_at DESC";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        if (!string.IsNullOrEmpty(keyword)) cmd.Parameters.AddWithValue("@keyword", "%" + keyword + "%");
                        if (categoryId.HasValue) cmd.Parameters.AddWithValue("@catId", categoryId.Value);
                        if (brandId.HasValue) cmd.Parameters.AddWithValue("@brandId", brandId.Value);
                        if (!string.IsNullOrEmpty(search)) cmd.Parameters.AddWithValue("@search", "%" + search.ToLower() + "%");

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                products.Add(new Product
                                {
                                    product_id = Convert.ToInt32(reader["product_id"]),
                                    product_name = reader["product_name"].ToString(),
                                    base_price = Convert.ToDecimal(reader["base_price"]),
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
        // 2. XEM CHI TIẾT 1 SẢN PHẨM 
        // ==========================================================
        public IActionResult Details(int id)
        {
            Product product = null;
            List<ProductVariant> variants = new List<ProductVariant>();
            List<Review> productReviews = new List<Review>();

            ViewBag.HasPurchased = false;
            ViewBag.HasReviewed = false;

            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string sql = @"
                        SELECT p.product_id, p.product_name, p.base_price, p.discount_price, p.description, p.image_url, 
                               c.category_name, b.brand_name 
                        FROM Products p
                        LEFT JOIN Categories c ON p.category_id = c.category_id
                        LEFT JOIN Brands b ON p.brand_id = b.brand_id
                        WHERE p.product_id = @id";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                product = new Product
                                {
                                    product_id = Convert.ToInt32(reader["product_id"]),
                                    product_name = reader["product_name"].ToString(),
                                    base_price = Convert.ToDecimal(reader["base_price"]),
                                    discount_price = reader["discount_price"] != DBNull.Value ? Convert.ToDecimal(reader["discount_price"]) : 0,
                                    description = reader["description"].ToString(),
                                    image_url = reader["image_url"] != DBNull.Value ? reader["image_url"].ToString() : "https://placehold.co/500x500?text=No+Image",
                                    category_name = reader["category_name"] != DBNull.Value ? reader["category_name"].ToString() : "Khác",
                                    brand_name = reader["brand_name"] != DBNull.Value ? reader["brand_name"].ToString() : "Đang cập nhật",
                                    GalleryImages = new List<string>()
                                };
                            }
                        }
                    }

                    if (product == null) return RedirectToAction("Index");

                    string sqlGal = "SELECT image_url FROM Product_Images WHERE product_id = @id";
                    using (SqlCommand cmdGal = new SqlCommand(sqlGal, conn))
                    {
                        cmdGal.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader readerGal = cmdGal.ExecuteReader())
                        {
                            while (readerGal.Read()) { product.GalleryImages.Add(readerGal["image_url"].ToString()); }
                        }
                    }

                    string sqlVar = "SELECT * FROM Product_Variants WHERE product_id = @id AND stock_quantity > 0";
                    using (SqlCommand cmdVar = new SqlCommand(sqlVar, conn))
                    {
                        cmdVar.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader readerVar = cmdVar.ExecuteReader())
                        {
                            while (readerVar.Read())
                            {
                                variants.Add(new ProductVariant
                                {
                                    variant_id = Convert.ToInt32(readerVar["variant_id"]),
                                    sku = readerVar["sku"] != DBNull.Value ? readerVar["sku"].ToString() : "",
                                    size = readerVar["size"] != DBNull.Value ? readerVar["size"].ToString() : "",
                                    color = readerVar["color"] != DBNull.Value ? readerVar["color"].ToString() : "",
                                    stock_quantity = Convert.ToInt32(readerVar["stock_quantity"]),
                                    image_url = readerVar["image_url"] != DBNull.Value ? readerVar["image_url"].ToString() : ""
                                });
                            }
                        }
                    }

                    string sqlReviews = @"
                        SELECT r.rating, r.comment, r.created_at, u.full_name AS customer_name 
                        FROM Reviews r
                        JOIN Users u ON r.user_id = u.user_id
                        WHERE r.product_id = @id AND r.status = 1
                        ORDER BY r.created_at DESC";

                    using (SqlCommand cmdRev = new SqlCommand(sqlReviews, conn))
                    {
                        cmdRev.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader readerRev = cmdRev.ExecuteReader())
                        {
                            while (readerRev.Read())
                            {
                                productReviews.Add(new Review
                                {
                                    rating = Convert.ToInt32(readerRev["rating"]),
                                    comment = readerRev["comment"] != DBNull.Value ? readerRev["comment"].ToString() : "",
                                    created_at = Convert.ToDateTime(readerRev["created_at"]),
                                    customer_name = readerRev["customer_name"] != DBNull.Value ? readerRev["customer_name"].ToString() : "Khách hàng"
                                });
                            }
                        }
                    }

                    // KIỂM TRA QUYỀN ĐÁNH GIÁ 
                    var userIdStr = HttpContext.Session.GetString("UserId");
                    if (!string.IsNullOrEmpty(userIdStr))
                    {
                        int uId = int.Parse(userIdStr);

                        // Đã mua hàng chưa?
                        string sqlCheckBuy = @"
                            SELECT COUNT(1) FROM Orders o 
                            INNER JOIN Order_Items oi ON o.order_id = oi.order_id
                            INNER JOIN Product_Variants pv ON oi.variant_id = pv.variant_id
                            WHERE o.user_id = @uId AND pv.product_id = @pId AND o.order_status = N'Hoàn thành'";

                        using (SqlCommand cmdBuy = new SqlCommand(sqlCheckBuy, conn))
                        {
                            cmdBuy.Parameters.AddWithValue("@uId", uId);
                            cmdBuy.Parameters.AddWithValue("@pId", id);
                            int buyCount = Convert.ToInt32(cmdBuy.ExecuteScalar());
                            if (buyCount > 0) ViewBag.HasPurchased = true;
                        }

                        // Đã đánh giá chưa?
                        string sqlCheckRev = "SELECT COUNT(1) FROM Reviews WHERE user_id = @uId AND product_id = @pId";
                        using (SqlCommand cmdRevCheck = new SqlCommand(sqlCheckRev, conn))
                        {
                            cmdRevCheck.Parameters.AddWithValue("@uId", uId);
                            cmdRevCheck.Parameters.AddWithValue("@pId", id);
                            int revCount = Convert.ToInt32(cmdRevCheck.ExecuteScalar());
                            if (revCount > 0) ViewBag.HasReviewed = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Lỗi hệ thống: " + ex.Message;
            }

            ViewBag.Variants = variants;
            ViewBag.Reviews = productReviews;

            return View(product);
        }

        // ==========================================================
        // HÀM GỬI ĐÁNH GIÁ
        // ==========================================================
        [HttpPost]
        public IActionResult SubmitReview(int product_id, int rating, string comment)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr))
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để đánh giá!";
                return RedirectToAction("Details", new { id = product_id });
            }

            int userId = int.Parse(userIdStr);
            string connStr = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string checkSql = "SELECT COUNT(1) FROM Reviews WHERE user_id = @uId AND product_id = @pId";
                using (SqlCommand cmdCheck = new SqlCommand(checkSql, conn))
                {
                    cmdCheck.Parameters.AddWithValue("@uId", userId);
                    cmdCheck.Parameters.AddWithValue("@pId", product_id);
                    int count = Convert.ToInt32(cmdCheck.ExecuteScalar());
                    if (count > 0)
                    {
                        TempData["ErrorMessage"] = "Bạn đã đánh giá sản phẩm này rồi!";
                        return RedirectToAction("Details", new { id = product_id });
                    }
                }

                string sql = "INSERT INTO Reviews (product_id, user_id, rating, comment, status, created_at) VALUES (@pId, @uId, @rating, @comment, 1, GETDATE())";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@pId", product_id);
                    cmd.Parameters.AddWithValue("@uId", userId);
                    cmd.Parameters.AddWithValue("@rating", rating);
                    cmd.Parameters.AddWithValue("@comment", string.IsNullOrEmpty(comment) ? (object)DBNull.Value : comment);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["ReviewSuccess"] = "Cảm ơn bạn đã đánh giá sản phẩm!";
            return RedirectToAction("Details", new { id = product_id });
        }

        // ==========================================================
        // 3. TRANG DANH MỤC NỔI BẬT 
        // ==========================================================
        public IActionResult Featured(string type, string price)
        {
            List<Product> products = new List<Product>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            string title = "Danh Mục Sản Phẩm";
            string sqlCondition = "";

            if (type == "giaybongda")
            {
                title = "GIÀY BÓNG ĐÁ";
                sqlCondition = "LOWER(c.category_name) LIKE N'%bóng đá%' AND LOWER(p.product_name) LIKE N'%giày%'";
            }
            else if (type == "votcaulong")
            {
                title = "VỢT CẦU LÔNG";
                sqlCondition = "LOWER(c.category_name) LIKE N'%cầu lông%' AND LOWER(p.product_name) LIKE N'%vợt%'";
            }
            else if (type == "quanao")
            {
                title = "QUẦN ÁO THỂ THAO";
                sqlCondition = "LOWER(p.product_name) LIKE N'%quần áo%' OR LOWER(c.category_name) LIKE N'%quần áo%'";
            }
            else
            {
                return RedirectToAction("Index");
            }

            ViewBag.CurrentType = type;
            ViewBag.CurrentPrice = price;
            ViewBag.Title = title;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = $@"
                        SELECT p.product_id, p.product_name, p.base_price, p.discount_price, c.category_name, p.image_url 
                        FROM Products p
                        LEFT JOIN Categories c ON p.category_id = c.category_id
                        WHERE ({sqlCondition})";

                    if (!string.IsNullOrEmpty(price))
                    {
                        if (price == "duoi500") sql += " AND p.base_price < 500000";
                        else if (price == "500den1000") sql += " AND p.base_price >= 500000 AND p.base_price <= 1000000";
                        else if (price == "tren1000") sql += " AND p.base_price > 1000000";
                    }

                    sql += " ORDER BY p.created_at DESC";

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
                ViewBag.ErrorMessage = "Lỗi kết nối: " + ex.Message;
            }

            return View(products);
        }
    }
}