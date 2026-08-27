using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using WySport.Models;

namespace WySport.Controllers
{
    public class CartController : Controller
    {
        private readonly IConfiguration _configuration;

        public CartController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private List<CartItem> GetCartItems()
        {
            var sessionCart = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(sessionCart))
            {
                return new List<CartItem>();
            }
            return JsonSerializer.Deserialize<List<CartItem>>(sessionCart);
        }

        private void SaveCartSession(List<CartItem> cart)
        {
            var jsonCart = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString("Cart", jsonCart);

            var userId = HttpContext.Session.GetString("UserId");
            if (!string.IsNullOrEmpty(userId))
            {
                string connStr = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    string sql = "UPDATE Users SET cart_data = @cartData WHERE user_id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@cartData", jsonCart);
                        cmd.Parameters.AddWithValue("@id", userId);
                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        // ==========================================
        // 1. HIỂN THỊ TRANG GIỎ HÀNG (LOAD KÈM BIẾN THỂ)
        // ==========================================
        public IActionResult Index()
        {
            var fullName = HttpContext.Session.GetString("FullName");
            if (string.IsNullOrEmpty(fullName))
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để xem giỏ hàng!";
                return Redirect("/");
            }

            var cart = GetCartItems();

            // ĐÃ THÊM: Truy vấn lấy tất cả các phân loại màu/size để khách có thể đổi
            var allVariants = new Dictionary<int, List<ProductVariant>>();
            if (cart.Count > 0)
            {
                var productIds = cart.Select(c => c.product_id).Distinct().ToList();
                string connStr = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    string idList = string.Join(",", productIds);
                    string sql = $"SELECT variant_id, product_id, color, size, image_url, stock_quantity FROM Product_Variants WHERE product_id IN ({idList})";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        conn.Open();
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int pId = Convert.ToInt32(reader["product_id"]);
                                if (!allVariants.ContainsKey(pId)) allVariants[pId] = new List<ProductVariant>();

                                allVariants[pId].Add(new ProductVariant
                                {
                                    variant_id = Convert.ToInt32(reader["variant_id"]),
                                    product_id = pId,
                                    color = reader["color"]?.ToString(),
                                    size = reader["size"]?.ToString(),
                                    image_url = reader["image_url"]?.ToString(),
                                    stock_quantity = Convert.ToInt32(reader["stock_quantity"])
                                });
                            }
                        }
                    }
                }
            }
            ViewBag.AllVariants = allVariants;

            return View(cart);
        }

        // =========================================================
        // 2. THÊM SẢN PHẨM VÀO GIỎ (ĐÃ FIX LỖI LẤY NHẦM ẢNH)
        // =========================================================
        [HttpPost]
        public IActionResult AddToCart(int product_id, int variant_id, int quantity)
        {
            var fullName = HttpContext.Session.GetString("FullName");
            if (string.IsNullOrEmpty(fullName))
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để thêm sản phẩm vào giỏ hàng!";
                string refError = Request.Headers["Referer"].ToString();
                return Redirect(string.IsNullOrEmpty(refError) ? "/" : refError);
            }

            var cart = GetCartItems();
            var existingItem = cart.FirstOrDefault(c => c.variant_id == variant_id);

            if (existingItem != null)
            {
                existingItem.quantity += quantity;
            }
            else
            {
                string connStr = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    // FIX LỖI ẢNH: Dùng CASE WHEN để ưu tiên lấy ảnh của Biến thể (v.image_url), nếu không có mới lấy ảnh Gốc (p.image_url)
                    string sql = @"
                        SELECT p.product_name, p.base_price, p.discount_price, 
                               CASE WHEN v.image_url IS NOT NULL AND v.image_url <> '' THEN v.image_url ELSE p.image_url END AS resolved_image, 
                               v.size, v.color 
                        FROM Product_Variants v
                        INNER JOIN Products p ON v.product_id = p.product_id
                        WHERE v.variant_id = @vId";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@vId", variant_id);
                        conn.Open();
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                decimal basePrice = Convert.ToDecimal(reader["base_price"]);
                                decimal discountPrice = reader["discount_price"] != DBNull.Value ? Convert.ToDecimal(reader["discount_price"]) : 0;
                                decimal finalPrice = (discountPrice > 0 && discountPrice < basePrice) ? discountPrice : basePrice;

                                cart.Add(new CartItem
                                {
                                    product_id = product_id,
                                    variant_id = variant_id,
                                    product_name = reader["product_name"].ToString(),
                                    size = reader["size"].ToString(),
                                    color = reader["color"].ToString(),
                                    price = finalPrice,
                                    quantity = quantity,
                                    image_url = reader["resolved_image"] != DBNull.Value ? reader["resolved_image"].ToString() : "/images/no-image.jpg"
                                });
                            }
                        }
                    }
                }
            }

            SaveCartSession(cart);
            TempData["SuccessMessage"] = "Đã thêm sản phẩm vào giỏ hàng!";

            string referer = Request.Headers["Referer"].ToString();
            return Redirect(string.IsNullOrEmpty(referer) ? "/" : referer);
        }

        // ==========================================
        // TÍNH NĂNG MỚI: ĐỔI PHÂN LOẠI TRONG GIỎ HÀNG
        // ==========================================
        [HttpPost]
        public IActionResult ChangeVariant(int old_variant_id, int new_variant_id)
        {
            if (old_variant_id == new_variant_id) return RedirectToAction("Index");

            var cart = GetCartItems();
            var oldItem = cart.FirstOrDefault(c => c.variant_id == old_variant_id);

            if (oldItem != null)
            {
                // Kiểm tra xem biến thể mới này đã có mặt sẵn trong giỏ hàng chưa (nếu có thì gộp số lượng lại)
                var existingNewItem = cart.FirstOrDefault(c => c.variant_id == new_variant_id);
                if (existingNewItem != null)
                {
                    existingNewItem.quantity += oldItem.quantity;
                    cart.Remove(oldItem);
                }
                else
                {
                    // Lấy thông tin biến thể mới từ DB và cập nhật đè lên cái cũ
                    string connStr = _configuration.GetConnectionString("DefaultConnection");
                    using (SqlConnection conn = new SqlConnection(connStr))
                    {
                        string sql = @"
                            SELECT p.product_name, p.base_price, p.discount_price, 
                                   CASE WHEN v.image_url IS NOT NULL AND v.image_url <> '' THEN v.image_url ELSE p.image_url END AS resolved_image, 
                                   v.size, v.color 
                            FROM Product_Variants v
                            INNER JOIN Products p ON v.product_id = p.product_id
                            WHERE v.variant_id = @vId";

                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@vId", new_variant_id);
                            conn.Open();
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    oldItem.variant_id = new_variant_id;
                                    oldItem.color = reader["color"].ToString();
                                    oldItem.size = reader["size"].ToString();
                                    oldItem.image_url = reader["resolved_image"] != DBNull.Value ? reader["resolved_image"].ToString() : "/images/no-image.jpg";

                                    decimal basePrice = Convert.ToDecimal(reader["base_price"]);
                                    decimal discountPrice = reader["discount_price"] != DBNull.Value ? Convert.ToDecimal(reader["discount_price"]) : 0;
                                    oldItem.price = (discountPrice > 0 && discountPrice < basePrice) ? discountPrice : basePrice;
                                }
                            }
                        }
                    }
                }
                SaveCartSession(cart);
                TempData["SuccessMessage"] = "Đã cập nhật phân loại thành công!";
            }
            return RedirectToAction("Index");
        }

        // ==========================================
        // 3. XÓA MÓN ĐỒ KHỎI GIỎ 
        // ==========================================
        public IActionResult Remove(int id)
        {
            var cart = GetCartItems();
            var itemToRemove = cart.FirstOrDefault(c => c.variant_id == id);

            if (itemToRemove != null)
            {
                cart.Remove(itemToRemove);
                SaveCartSession(cart);
                TempData["SuccessMessage"] = "Đã xóa sản phẩm khỏi giỏ hàng!";
            }

            return RedirectToAction("Index");
        }

        // ==========================================
        // 4. CẬP NHẬT SỐ LƯỢNG TRONG GIỎ HÀNG
        // ==========================================
        [HttpPost]
        public IActionResult UpdateQuantity(int variantId, int quantity)
        {
            var cart = GetCartItems();
            var item = cart.FirstOrDefault(c => c.variant_id == variantId);

            if (item != null)
            {
                if (quantity > 0)
                {
                    item.quantity = quantity;
                }
                else
                {
                    cart.Remove(item);
                }
                SaveCartSession(cart);
            }

            return RedirectToAction("Index");
        }
    }
}