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
    public class CheckoutController : Controller
    {
        private readonly IConfiguration _configuration;

        public CheckoutController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ==========================================
        // CÁC HÀM HỖ TRỢ LẤY VÀ LƯU GIỎ HÀNG
        // ==========================================
        private List<CartItem> GetCartItems()
        {
            var sessionCart = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(sessionCart)) return new List<CartItem>();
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
        // 1. NHẬN YÊU CẦU TỪ TRANG GIỎ HÀNG 
        // ==========================================
        [HttpPost]
        public IActionResult Index(string selectedIds)
        {
            if (!string.IsNullOrEmpty(selectedIds))
            {
                HttpContext.Session.SetString("SelectedVariants", selectedIds);
            }
            return RedirectToAction("Index");
        }

        // ==========================================
        // 2. HIỂN THỊ TRANG THANH TOÁN 
        // ==========================================
        [HttpGet]
        public IActionResult Index()
        {
            var fullName = HttpContext.Session.GetString("FullName");
            if (string.IsNullOrEmpty(fullName))
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để thanh toán!";
                return RedirectToAction("Index", "Home");
            }

            var fullCart = GetCartItems();
            var selectedIdsStr = HttpContext.Session.GetString("SelectedVariants");

            List<CartItem> checkoutCart = fullCart;
            if (!string.IsNullOrEmpty(selectedIdsStr))
            {
                var ids = selectedIdsStr.Split(',').Select(int.Parse).ToList();
                checkoutCart = fullCart.Where(c => ids.Contains(c.variant_id)).ToList();
            }

            if (checkoutCart.Count == 0)
            {
                TempData["ErrorMessage"] = "Không có sản phẩm nào được chọn để thanh toán!";
                return RedirectToAction("Index", "Cart");
            }

            int discountPercent = HttpContext.Session.GetInt32("DiscountPercent") ?? 0;
            string voucherCode = HttpContext.Session.GetString("VoucherCode") ?? "";

            ViewBag.FullName = fullName;
            ViewBag.DiscountPercent = discountPercent;
            ViewBag.VoucherCode = voucherCode;

            return View(checkoutCart);
        }

        // ==========================================
        // 3. XỬ LÝ ÁP DỤNG VOUCHER (CHỐNG LẠM DỤNG & HẾT HẠN)
        // ==========================================
        [HttpPost]
        public IActionResult ApplyVoucher(string voucherCode)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr))
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để sử dụng mã giảm giá!";
                return RedirectToAction("Index");
            }
            int userId = int.Parse(userIdStr);

            if (string.IsNullOrEmpty(voucherCode))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập mã giảm giá!";
                return RedirectToAction("Index");
            }

            string upperCode = voucherCode.ToUpper().Trim();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string sql = "SELECT voucher_id, discount_amount, is_active, expiration_date FROM Vouchers WHERE UPPER(LTRIM(RTRIM(code))) = @code";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@code", upperCode);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                TempData["ErrorMessage"] = $"Mã [{upperCode}] không tồn tại!";
                                return RedirectToAction("Index");
                            }

                            if (reader["is_active"] != DBNull.Value)
                            {
                                bool isActive = Convert.ToBoolean(reader["is_active"]);
                                if (!isActive)
                                {
                                    TempData["ErrorMessage"] = $"Mã [{upperCode}] hiện đang bị tạm dừng hoặc không hoạt động!";
                                    return RedirectToAction("Index");
                                }
                            }

                            if (reader["expiration_date"] != DBNull.Value)
                            {
                                DateTime endDate = Convert.ToDateTime(reader["expiration_date"]);
                                if (DateTime.Now > endDate)
                                {
                                    TempData["ErrorMessage"] = $"Mã [{upperCode}] đã hết hạn sử dụng vào ngày {endDate:dd/MM/yyyy}!";
                                    return RedirectToAction("Index");
                                }
                            }

                            int promoId = Convert.ToInt32(reader["voucher_id"]);
                            decimal rawDiscount = Math.Abs(Convert.ToDecimal(reader["discount_amount"]));
                            int discount = Convert.ToInt32(rawDiscount);

                            reader.Close();

                            string checkPromoSql = "SELECT COUNT(1) FROM Orders WHERE user_id = @uId AND promo_id = @pId AND order_status != N'Đã hủy'";
                            using (SqlCommand cmdCheckPromo = new SqlCommand(checkPromoSql, conn))
                            {
                                cmdCheckPromo.Parameters.AddWithValue("@uId", userId);
                                cmdCheckPromo.Parameters.AddWithValue("@pId", promoId);

                                int usedCount = Convert.ToInt32(cmdCheckPromo.ExecuteScalar());
                                if (usedCount > 0)
                                {
                                    TempData["ErrorMessage"] = $"Mã [{upperCode}] chỉ được sử dụng 1 lần cho mỗi tài khoản!";
                                    return RedirectToAction("Index");
                                }
                            }

                            if (discount > 100)
                            {
                                TempData["ErrorMessage"] = "Mức giảm giá không hợp lệ (>100%)!";
                            }
                            else if (discount > 0)
                            {
                                HttpContext.Session.SetInt32("DiscountPercent", discount);
                                HttpContext.Session.SetString("VoucherCode", upperCode);
                                TempData["SuccessMessage"] = $"Áp dụng mã {upperCode} thành công! Giảm {discount}%";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "LỖI CSDL: " + ex.Message;
            }
            return RedirectToAction("Index");
        }

        // ==========================================
        // 4. CHỐT ĐƠN HÀNG, TRỪ KHO VÀ LƯU THANH TOÁN
        // ==========================================
        [HttpPost]
        public IActionResult PlaceOrder(string customer_name, string phone, string email, string address, string payment_method)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr))
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập hết hạn!";
                return RedirectToAction("Index", "Home");
            }

            if (string.IsNullOrWhiteSpace(customer_name) || string.IsNullOrWhiteSpace(phone) || string.IsNullOrWhiteSpace(address))
            {
                TempData["ErrorMessage"] = "Hệ thống từ chối: Vui lòng nhập đầy đủ Họ tên, Số điện thoại và Địa chỉ giao hàng!";
                return RedirectToAction("Index");
            }

            int userId = int.Parse(userIdStr);
            var fullCart = GetCartItems();
            var selectedIdsStr = HttpContext.Session.GetString("SelectedVariants");
            List<CartItem> checkoutCart = fullCart;

            if (!string.IsNullOrEmpty(selectedIdsStr))
            {
                var ids = selectedIdsStr.Split(',').Select(int.Parse).ToList();
                checkoutCart = fullCart.Where(c => ids.Contains(c.variant_id)).ToList();
            }

            if (checkoutCart.Count == 0) return RedirectToAction("Index", "Cart");

            decimal subTotal = checkoutCart.Sum(x => x.Total);
            int discountPercent = HttpContext.Session.GetInt32("DiscountPercent") ?? 0;
            string voucherCode = HttpContext.Session.GetString("VoucherCode");

            decimal discountAmount = subTotal * discountPercent / 100m;
            decimal finalTotal = subTotal - discountAmount;

            string fullShippingAddress = $"Người nhận: {customer_name} | SĐT: {phone} | Email: {email} | Địa chỉ: {address}";

            // Xử lý chuỗi phương thức thanh toán mặc định
            string finalPaymentMethod = string.IsNullOrEmpty(payment_method) ? "COD" : payment_method;

            int finalOrderId = 0; // Biến này để lưu giữ ID đơn hàng vừa tạo xong

            string connStr = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                int? promoId = null;

                if (!string.IsNullOrEmpty(voucherCode))
                {
                    string sqlPromo = "SELECT voucher_id FROM Vouchers WHERE code = @code";
                    using (SqlCommand cmdPromo = new SqlCommand(sqlPromo, conn))
                    {
                        cmdPromo.Parameters.AddWithValue("@code", voucherCode);
                        object res = cmdPromo.ExecuteScalar();
                        if (res != null)
                        {
                            promoId = Convert.ToInt32(res);

                            string checkPromoSql = "SELECT COUNT(1) FROM Orders WHERE user_id = @uId AND promo_id = @pId AND order_status != N'Đã hủy'";
                            using (SqlCommand cmdCheckPromo = new SqlCommand(checkPromoSql, conn))
                            {
                                cmdCheckPromo.Parameters.AddWithValue("@uId", userId);
                                cmdCheckPromo.Parameters.AddWithValue("@pId", promoId);

                                int usedCount = Convert.ToInt32(cmdCheckPromo.ExecuteScalar());
                                if (usedCount > 0)
                                {
                                    HttpContext.Session.Remove("DiscountPercent");
                                    HttpContext.Session.Remove("VoucherCode");
                                    TempData["ErrorMessage"] = $"Mã khuyến mãi [{voucherCode}] đã được bạn sử dụng cho đơn hàng trước đó!";
                                    return RedirectToAction("Index");
                                }
                            }
                        }
                    }
                }

                using (SqlTransaction transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. LƯU VỎ ĐƠN HÀNG
                        string sqlOrder = @"INSERT INTO Orders (user_id, promo_id, total_amount, order_status, shipping_address, created_at) 
                                            OUTPUT INSERTED.order_id 
                                            VALUES (@userId, @promoId, @totalAmount, N'Chờ xử lý', @shippingAddress, GETDATE())";

                        int newOrderId = 0;
                        using (SqlCommand cmd = new SqlCommand(sqlOrder, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@userId", userId);
                            cmd.Parameters.AddWithValue("@promoId", (object)promoId ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@totalAmount", finalTotal);
                            cmd.Parameters.AddWithValue("@shippingAddress", fullShippingAddress);
                            newOrderId = (int)cmd.ExecuteScalar();
                            finalOrderId = newOrderId; // Lưu lại ID đơn hàng vừa tạo vào biến final
                        }

                        // 2. LƯU THÔNG TIN THANH TOÁN (Mới bổ sung để đồng bộ với Admin)
                        string sqlPayment = @"INSERT INTO Payments (order_id, payment_method, payment_status, payment_date) 
                                              VALUES (@oId, @pMethod, N'Chờ thanh toán', GETDATE())";
                        using (SqlCommand cmdPay = new SqlCommand(sqlPayment, conn, transaction))
                        {
                            cmdPay.Parameters.AddWithValue("@oId", newOrderId);
                            cmdPay.Parameters.AddWithValue("@pMethod", finalPaymentMethod);
                            cmdPay.ExecuteNonQuery();
                        }

                        // 3. LƯU CHI TIẾT MÓN HÀNG VÀ TRỪ KHO
                        string sqlItem = @"INSERT INTO Order_Items (order_id, variant_id, quantity, price_at_time) 
                                           VALUES (@orderId, @variantId, @qty, @price)";

                        string sqlDeductStock = @"UPDATE Product_Variants 
                                                  SET stock_quantity = stock_quantity - @qty 
                                                  WHERE variant_id = @variantId";

                        foreach (var item in checkoutCart)
                        {
                            using (SqlCommand cmdItem = new SqlCommand(sqlItem, conn, transaction))
                            {
                                cmdItem.Parameters.AddWithValue("@orderId", newOrderId);
                                cmdItem.Parameters.AddWithValue("@variantId", item.variant_id);
                                cmdItem.Parameters.AddWithValue("@qty", item.quantity);
                                cmdItem.Parameters.AddWithValue("@price", item.price);
                                cmdItem.ExecuteNonQuery();
                            }

                            using (SqlCommand cmdStock = new SqlCommand(sqlDeductStock, conn, transaction))
                            {
                                cmdStock.Parameters.AddWithValue("@qty", item.quantity);
                                cmdStock.Parameters.AddWithValue("@variantId", item.variant_id);
                                cmdStock.ExecuteNonQuery();
                            }
                        }

                        // 4. XÓA KHỎI GIỎ HÀNG
                        foreach (var item in checkoutCart)
                        {
                            fullCart.RemoveAll(c => c.variant_id == item.variant_id);
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        TempData["ErrorMessage"] = "Lỗi lưu đơn hàng: " + ex.Message;
                        return RedirectToAction("Index");
                    }
                }
            }

            SaveCartSession(fullCart);

            HttpContext.Session.Remove("SelectedVariants");
            HttpContext.Session.Remove("DiscountPercent");
            HttpContext.Session.Remove("VoucherCode");

            // KIỂM TRA: Nếu khách chọn chuyển khoản thì chuyển hướng qua màn hình quét QR Code
            if (finalPaymentMethod.Contains("Chuyển khoản"))
            {
                return RedirectToAction("Payment", new { orderId = finalOrderId });
            }

            // Mặc định: Thanh toán COD (Tiền mặt)
            TempData["SuccessMessage"] = "🎉 Đặt hàng thành công! Đơn hàng sẽ được thanh toán khi nhận hàng (COD).";
            return RedirectToAction("Index", "Home");
        }

        // ==========================================
        // 5. HIỂN THỊ TRANG QUÉT MÃ QR CHUYỂN KHOẢN
        // ==========================================
        [HttpGet]
        public IActionResult Payment(int orderId)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Index", "Home");

            string connStr = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                // Lấy ra tổng tiền của đơn hàng vừa đặt
                string sql = "SELECT total_amount FROM Orders WHERE order_id = @id AND user_id = @userId";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", orderId);
                    cmd.Parameters.AddWithValue("@userId", userIdStr);
                    var result = cmd.ExecuteScalar();

                    if (result == null)
                    {
                        TempData["ErrorMessage"] = "Không tìm thấy thông tin đơn hàng!";
                        return RedirectToAction("Index", "Home");
                    }

                    // Truyền Mã Đơn và Số tiền xuống View để render QR Code
                    ViewBag.OrderId = orderId;
                    ViewBag.TotalAmount = Convert.ToInt32(Convert.ToDecimal(result));
                }
            }
            return View();
        }
    }
}