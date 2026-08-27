using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using WySport.Models;

namespace WySport.Controllers
{
    public class OrderController : Controller
    {
        private readonly IConfiguration _configuration;

        public OrderController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ==========================================
        // 1. HIỂN THỊ DANH SÁCH ĐƠN HÀNG CỦA KHÁCH HÀNG
        // ==========================================
        public IActionResult Index()
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Index", "Home");
            int userId = int.Parse(userIdStr);

            List<OrderViewModel> orders = new List<OrderViewModel>();
            string connStr = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT * FROM Orders WHERE user_id = @userId ORDER BY created_at DESC";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@userId", userId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            orders.Add(new OrderViewModel
                            {
                                order_id = Convert.ToInt32(reader["order_id"]),
                                total_amount = Convert.ToDecimal(reader["total_amount"]),
                                order_status = reader["order_status"].ToString(),
                                created_at = Convert.ToDateTime(reader["created_at"]),
                                cancel_reason = reader["cancel_reason"] != DBNull.Value ? reader["cancel_reason"].ToString() : ""
                            });
                        }
                    }
                }
            }
            return View(orders);
        }

        // ==========================================
        // 2. XỬ LÝ YÊU CẦU HỦY ĐƠN HÀNG
        // ==========================================
        [HttpPost]
        public IActionResult CancelOrder(int orderId, string reasonOption, string otherReason)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Index", "Home");
            int userId = int.Parse(userIdStr);

            string finalReason = reasonOption == "Khác" ? otherReason : reasonOption;
            string connStr = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string checkSql = "SELECT order_status FROM Orders WHERE order_id = @orderId AND user_id = @userId";
                string currentStatus = "";
                using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@orderId", orderId);
                    checkCmd.Parameters.AddWithValue("@userId", userId);
                    var result = checkCmd.ExecuteScalar();
                    if (result != null) currentStatus = result.ToString();
                }

                if (currentStatus == "Đang giao" || currentStatus == "Đang vận chuyển" || currentStatus == "Đang chuẩn bị" || currentStatus == "Đã giao")
                {
                    TempData["ErrorMessage"] = "Không thể hủy do đơn hàng đang được chuẩn bị hoặc đang giao!";
                }
                else if (currentStatus == "Chờ xử lý" || currentStatus == "Đã xác nhận")
                {
                    string updateSql = @"UPDATE Orders SET order_status = N'Yêu cầu hủy', cancel_reason = @reason WHERE order_id = @orderId";
                    using (SqlCommand updateCmd = new SqlCommand(updateSql, conn))
                    {
                        updateCmd.Parameters.AddWithValue("@reason", finalReason ?? (object)DBNull.Value);
                        updateCmd.Parameters.AddWithValue("@orderId", orderId);
                        updateCmd.ExecuteNonQuery();
                    }
                    TempData["SuccessMessage"] = $"Đã gửi yêu cầu hủy đơn hàng #{orderId}. Vui lòng chờ Admin phê duyệt!";
                }
                else if (currentStatus == "Yêu cầu hủy")
                {
                    TempData["ErrorMessage"] = "Đơn hàng này đã được gửi yêu cầu hủy trước đó rồi!";
                }
            }
            return RedirectToAction("Index");
        }

        // ==========================================
        // 3. HIỂN THỊ CHI TIẾT MỘT ĐƠN HÀNG
        // ==========================================
        [HttpGet]
        public IActionResult Details(int id)
        {
            OrderDetailsViewModel viewModel = new OrderDetailsViewModel();
            viewModel.OrderInfo = new Order();
            viewModel.Items = new List<OrderItem>();

            string connStr = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
                    SELECT 
                        o.order_id, o.created_at, o.shipping_address, o.total_amount, o.order_status, o.cancel_reason,
                        oi.quantity, oi.price_at_time, oi.variant_id,
                        p.product_id, p.product_name 
                    FROM Orders o
                    INNER JOIN Order_Items oi ON o.order_id = oi.order_id
                    INNER JOIN Product_Variants pv ON oi.variant_id = pv.variant_id
                    INNER JOIN Products p ON pv.product_id = p.product_id
                    WHERE o.order_id = @id";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        bool isOrderLoaded = false;
                        while (reader.Read())
                        {
                            if (!isOrderLoaded)
                            {
                                viewModel.OrderInfo.order_id = Convert.ToInt32(reader["order_id"]);
                                viewModel.OrderInfo.order_date = Convert.ToDateTime(reader["created_at"]);
                                viewModel.OrderInfo.customer_name = reader["shipping_address"].ToString();
                                viewModel.OrderInfo.total_amount = Convert.ToDecimal(reader["total_amount"]);
                                viewModel.OrderInfo.status = reader["order_status"].ToString();
                                viewModel.OrderInfo.cancel_reason = reader["cancel_reason"] != DBNull.Value ? reader["cancel_reason"].ToString() : "";
                                isOrderLoaded = true;
                            }

                            viewModel.Items.Add(new OrderItem
                            {
                                product_name = reader["product_name"] != DBNull.Value ? reader["product_name"].ToString() : "Sản phẩm",
                                quantity = Convert.ToInt32(reader["quantity"]),
                                price = Convert.ToDecimal(reader["price_at_time"]),
                                product_id = Convert.ToInt32(reader["product_id"])
                            });
                        }
                    }
                }
            }

            if (viewModel.OrderInfo.order_id == 0)
            {
                TempData["ErrorMessage"] = "Không tìm thấy dữ liệu chi tiết của đơn hàng này!";
                return RedirectToAction("Index");
            }

            return View(viewModel);
        }

        // ==========================================
        // 4. CHỨC NĂNG XÓA VĨNH VIỄN ĐƠN HÀNG
        // ==========================================
        [HttpPost]
        public IActionResult DeleteOrder(int id)
        {
            string connStr = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                using (SqlTransaction transaction = conn.BeginTransaction())
                {
                    try
                    {
                        string sqlItems = "DELETE FROM Order_Items WHERE order_id = @id";
                        using (SqlCommand cmdItems = new SqlCommand(sqlItems, conn, transaction))
                        {
                            cmdItems.Parameters.AddWithValue("@id", id);
                            cmdItems.ExecuteNonQuery();
                        }

                        string sqlOrder = "DELETE FROM Orders WHERE order_id = @id";
                        using (SqlCommand cmdOrder = new SqlCommand(sqlOrder, conn, transaction))
                        {
                            cmdOrder.Parameters.AddWithValue("@id", id);
                            cmdOrder.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        TempData["SuccessMessage"] = $"Đã xóa vĩnh viễn đơn hàng #{id} khỏi hệ thống!";
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        TempData["ErrorMessage"] = "Lỗi hệ thống khi xóa: " + ex.Message;
                    }
                }
            }
            return RedirectToAction("Index");
        }

        // ==========================================
        // 5. XÁC NHẬN ĐÃ NHẬN ĐƯỢC HÀNG
        // ==========================================
        [HttpPost]
        public IActionResult ConfirmReceipt(int orderId)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Index", "Home");
            int userId = int.Parse(userIdStr);

            string connStr = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string sql = @"UPDATE Orders 
                               SET order_status = N'Hoàn thành' 
                               WHERE order_id = @orderId AND user_id = @userId 
                               AND (order_status LIKE N'%Đang giao%' OR order_status LIKE N'%Đã giao%')";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@orderId", orderId);
                    cmd.Parameters.AddWithValue("@userId", userId);
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        TempData["SuccessMessage"] = "Xác nhận nhận hàng thành công! Bây giờ bạn có thể đánh giá sản phẩm.";
                    }
                    else
                    {
                        string debugSql = "SELECT user_id, order_status FROM Orders WHERE order_id = @orderId";
                        using (SqlCommand dbgCmd = new SqlCommand(debugSql, conn))
                        {
                            dbgCmd.Parameters.AddWithValue("@orderId", orderId);
                            using (SqlDataReader reader = dbgCmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    int dbUserId = Convert.ToInt32(reader["user_id"]);
                                    string dbStatus = reader["order_status"].ToString();

                                    if (dbUserId != userId)
                                    {
                                        TempData["ErrorMessage"] = $"Lỗi bảo mật: Bạn đang dùng UserID={userId} nhưng đơn này của UserID={dbUserId}.";
                                    }
                                    else
                                    {
                                        TempData["ErrorMessage"] = $"Lỗi trạng thái: Trạng thái trong Database đang là [{dbStatus}], không được phép xác nhận.";
                                    }
                                }
                                else
                                {
                                    TempData["ErrorMessage"] = "Lỗi: Không tìm thấy đơn hàng trong Database.";
                                }
                            }
                        }
                    }
                }
            }

            return RedirectToAction("Details", new { id = orderId });
        }

        // ==========================================
        // 6. XỬ LÝ LƯU ĐÁNH GIÁ SẢN PHẨM 
        // ==========================================
        [HttpPost]
        public IActionResult SubmitReview(int orderId, int productId, int rating, string comment)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Index", "Home");
            int userId = int.Parse(userIdStr);

            string connStr = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                // Kiểm tra xem đơn hàng đã ở trạng thái "Hoàn thành" chưa?
                string checkOrderSql = "SELECT order_status FROM Orders WHERE order_id = @orderId AND user_id = @userId";
                string currentStatus = "";
                using (SqlCommand cmdCheck = new SqlCommand(checkOrderSql, conn))
                {
                    cmdCheck.Parameters.AddWithValue("@orderId", orderId);
                    cmdCheck.Parameters.AddWithValue("@userId", userId);
                    var result = cmdCheck.ExecuteScalar();
                    if (result != null) currentStatus = result.ToString();
                }

                if (currentStatus != "Hoàn thành" && currentStatus != "Đã nhận hàng")
                {
                    TempData["ErrorMessage"] = "Bạn phải xác nhận đã nhận hàng mới được đánh giá!";
                    return RedirectToAction("Details", new { id = orderId });
                }

                // Kiểm tra chống Spam
                string checkReviewSql = "SELECT COUNT(*) FROM Reviews WHERE order_id = @orderId AND product_id = @productId AND user_id = @userId";
                using (SqlCommand cmdSpam = new SqlCommand(checkReviewSql, conn))
                {
                    cmdSpam.Parameters.AddWithValue("@orderId", orderId);
                    cmdSpam.Parameters.AddWithValue("@productId", productId);
                    cmdSpam.Parameters.AddWithValue("@userId", userId);
                    int count = (int)cmdSpam.ExecuteScalar();

                    if (count > 0)
                    {
                        TempData["ErrorMessage"] = "Bạn đã đánh giá sản phẩm này rồi!";
                        return RedirectToAction("Details", new { id = orderId });
                    }
                }

                // Lưu đánh giá vào Database
                string insertSql = @"INSERT INTO Reviews (order_id, product_id, user_id, rating, comment, created_at, status) 
                                     VALUES (@orderId, @productId, @userId, @rating, @comment, GETDATE(), 1)";
                using (SqlCommand cmdInsert = new SqlCommand(insertSql, conn))
                {
                    cmdInsert.Parameters.AddWithValue("@orderId", orderId);
                    cmdInsert.Parameters.AddWithValue("@productId", productId);
                    cmdInsert.Parameters.AddWithValue("@userId", userId);
                    cmdInsert.Parameters.AddWithValue("@rating", rating);
                    cmdInsert.Parameters.AddWithValue("@comment", string.IsNullOrEmpty(comment) ? (object)DBNull.Value : comment);

                    cmdInsert.ExecuteNonQuery();
                }

                // ĐÃ ĐỔI TÊN THÀNH ReviewSuccess ĐỂ GỌI POPUP CẢM ƠN
                TempData["ReviewSuccess"] = "Đánh giá của bạn đã được gửi thành công!";
            }

            return RedirectToAction("Details", new { id = orderId });
        }
    }
}