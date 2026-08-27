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
    public class OrdersController : Controller
    {
        private readonly IConfiguration _configuration;

        public OrdersController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ==========================================================
        // 1. HIỂN THỊ DANH SÁCH ĐƠN HÀNG (ĐÃ ẨN CÁC ĐƠN "ĐÃ HỦY")
        // ==========================================================
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Index", "Home", new { area = "" });

            List<Order> orderList = new List<Order>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    // THÊM ĐIỀU KIỆN WHERE ĐỂ ẨN ĐƠN HÀNG ĐÃ HỦY KHỎI MẮT ADMIN
                    string sql = @"
                        SELECT 
                            o.order_id, 
                            u.full_name AS customer_name, 
                            u.phone, 
                            o.shipping_address AS address, 
                            o.total_amount, 
                            o.created_at AS order_date, 
                            o.order_status AS status,
                            o.cancel_reason
                        FROM Orders o
                        LEFT JOIN Users u ON o.user_id = u.user_id
                        WHERE o.order_status != N'Đã hủy'
                        ORDER BY o.created_at DESC";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                orderList.Add(new Order
                                {
                                    order_id = Convert.ToInt32(reader["order_id"]),
                                    customer_name = reader["customer_name"] != DBNull.Value ? reader["customer_name"].ToString() : "Khách vãng lai",
                                    phone = reader["phone"] != DBNull.Value ? reader["phone"].ToString() : "Chưa cập nhật",
                                    address = reader["address"] != DBNull.Value ? reader["address"].ToString() : "Chưa cập nhật",
                                    total_amount = reader["total_amount"] != DBNull.Value ? Convert.ToDecimal(reader["total_amount"]) : 0,
                                    order_date = reader["order_date"] != DBNull.Value ? Convert.ToDateTime(reader["order_date"]) : DateTime.Now,
                                    status = reader["status"] != DBNull.Value ? reader["status"].ToString() : "Đã xác nhận",
                                    cancel_reason = reader["cancel_reason"] != DBNull.Value ? reader["cancel_reason"].ToString() : ""
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi tải dữ liệu đơn hàng: " + ex.Message;
            }

            return View(orderList);
        }

        // ==========================================================
        // 2. CẬP NHẬT TRẠNG THÁI (NẾU HỦY THÌ HOÀN KHO & ĐỔI TRẠNG THÁI CHỨ KHÔNG XÓA)
        // ==========================================================
        public IActionResult UpdateStatus(int id, string newStatus)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    if (newStatus == "Đã hủy")
                    {
                        using (SqlTransaction transaction = conn.BeginTransaction())
                        {
                            try
                            {
                                // Bước 1: Lấy danh sách sản phẩm để Hoàn kho
                                string getItemsSql = "SELECT variant_id, quantity FROM Order_Items WHERE order_id = @id";
                                List<(int variantId, int qty)> itemsToRestore = new List<(int, int)>();
                                using (SqlCommand cmdGet = new SqlCommand(getItemsSql, conn, transaction))
                                {
                                    cmdGet.Parameters.AddWithValue("@id", id);
                                    using (SqlDataReader reader = cmdGet.ExecuteReader())
                                    {
                                        while (reader.Read())
                                        {
                                            itemsToRestore.Add((
                                                Convert.ToInt32(reader["variant_id"]),
                                                Convert.ToInt32(reader["quantity"])
                                            ));
                                        }
                                    }
                                }

                                // Bước 2: Hoàn số lượng về lại kho
                                string restoreStockSql = "UPDATE Product_Variants SET stock_quantity = stock_quantity + @qty WHERE variant_id = @vId";
                                foreach (var item in itemsToRestore)
                                {
                                    using (SqlCommand cmdRestore = new SqlCommand(restoreStockSql, conn, transaction))
                                    {
                                        cmdRestore.Parameters.AddWithValue("@qty", item.qty);
                                        cmdRestore.Parameters.AddWithValue("@vId", item.variantId);
                                        cmdRestore.ExecuteNonQuery();
                                    }
                                }

                                // Bước 3: Cập nhật trạng thái thành Đã hủy (KHÔNG DELETE ĐỂ KHÁCH CÒN THẤY)
                                string updateOrderSql = "UPDATE Orders SET order_status = N'Đã hủy' WHERE order_id = @id";
                                using (SqlCommand cmdUpdate = new SqlCommand(updateOrderSql, conn, transaction))
                                {
                                    cmdUpdate.Parameters.AddWithValue("@id", id);
                                    cmdUpdate.ExecuteNonQuery();
                                }

                                transaction.Commit();
                                TempData["SuccessMessage"] = $"Đã hủy đơn #{id}: Đơn hàng đã được ẩn khỏi danh sách và hoàn lại tồn kho!";
                            }
                            catch (Exception ex)
                            {
                                transaction.Rollback();
                                TempData["ErrorMessage"] = "Lỗi khi hoàn kho & hủy đơn: " + ex.Message;
                            }
                        }
                    }
                    else
                    {
                        // CÁC TRẠNG THÁI KHÁC THÌ CẬP NHẬT BÌNH THƯỜNG
                        string sql = "UPDATE Orders SET order_status = @status";
                        if (newStatus == "Đã xác nhận") sql += ", cancel_reason = NULL";
                        sql += " WHERE order_id = @id";

                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@status", newStatus);
                            cmd.Parameters.AddWithValue("@id", id);
                            cmd.ExecuteNonQuery();
                        }
                        TempData["SuccessMessage"] = $"Đã cập nhật đơn hàng #{id} thành: {newStatus}";
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi hệ thống: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ==========================================================
        // 3. XEM CHI TIẾT ĐƠN HÀNG 
        // ==========================================================
        [HttpGet]
        public IActionResult Details(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Index", "Home", new { area = "" });

            OrderDetailsViewModel viewModel = new OrderDetailsViewModel();
            viewModel.Items = new List<OrderItem>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string sqlOrder = @"
                        SELECT 
                            o.order_id, 
                            u.full_name AS customer_name, 
                            u.phone, 
                            o.shipping_address AS address, 
                            o.total_amount, 
                            o.created_at AS order_date, 
                            o.order_status AS status,
                            o.cancel_reason
                        FROM Orders o
                        LEFT JOIN Users u ON o.user_id = u.user_id
                        WHERE o.order_id = @id";

                    using (SqlCommand cmdOrder = new SqlCommand(sqlOrder, conn))
                    {
                        cmdOrder.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader reader = cmdOrder.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                viewModel.OrderInfo = new Order
                                {
                                    order_id = Convert.ToInt32(reader["order_id"]),
                                    customer_name = reader["customer_name"] != DBNull.Value ? reader["customer_name"].ToString() : "Khách vãng lai",
                                    phone = reader["phone"] != DBNull.Value ? reader["phone"].ToString() : "Chưa cập nhật",
                                    address = reader["address"] != DBNull.Value ? reader["address"].ToString() : "Chưa cập nhật",
                                    total_amount = reader["total_amount"] != DBNull.Value ? Convert.ToDecimal(reader["total_amount"]) : 0,
                                    order_date = reader["order_date"] != DBNull.Value ? Convert.ToDateTime(reader["order_date"]) : DateTime.Now,
                                    status = reader["status"] != DBNull.Value ? reader["status"].ToString() : "Chờ xác nhận",
                                    cancel_reason = reader["cancel_reason"] != DBNull.Value ? reader["cancel_reason"].ToString() : ""
                                };
                            }
                            else
                            {
                                TempData["ErrorMessage"] = "Không tìm thấy đơn hàng này!";
                                return RedirectToAction("Index");
                            }
                        }
                    }

                    string sqlItems = @"
                        SELECT 
                            oi.order_id, 
                            oi.quantity, 
                            oi.price_at_time AS price, 
                            p.product_name 
                        FROM Order_Items oi
                        LEFT JOIN Product_Variants pv ON oi.variant_id = pv.variant_id
                        LEFT JOIN Products p ON pv.product_id = p.product_id
                        WHERE oi.order_id = @id";

                    using (SqlCommand cmdItems = new SqlCommand(sqlItems, conn))
                    {
                        cmdItems.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader reader = cmdItems.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                viewModel.Items.Add(new OrderItem
                                {
                                    order_id = Convert.ToInt32(reader["order_id"]),
                                    quantity = Convert.ToInt32(reader["quantity"]),
                                    price = Convert.ToDecimal(reader["price"]),
                                    product_name = reader["product_name"] != DBNull.Value ? reader["product_name"].ToString() : "Sản phẩm không xác định (Đã bị xóa)"
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi tải chi tiết đơn hàng: " + ex.Message;
                return RedirectToAction("Index");
            }

            return View(viewModel);
        }

        // ==========================================================
        // 4. XÓA VĨNH VIỄN KÈM HOÀN KHO (Dùng khi bạn lỡ tay có rác trong database cần dọn sạch)
        // ==========================================================
        [HttpPost]
        public IActionResult DeleteOrder(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Index", "Home", new { area = "" });

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlTransaction transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // Hoàn lại tồn kho trước
                        string getItemsSql = "SELECT variant_id, quantity FROM Order_Items WHERE order_id = @id";
                        List<(int variantId, int qty)> itemsToRestore = new List<(int, int)>();
                        using (SqlCommand cmdGet = new SqlCommand(getItemsSql, conn, transaction))
                        {
                            cmdGet.Parameters.AddWithValue("@id", id);
                            using (SqlDataReader reader = cmdGet.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    itemsToRestore.Add((Convert.ToInt32(reader["variant_id"]), Convert.ToInt32(reader["quantity"])));
                                }
                            }
                        }

                        string restoreStockSql = "UPDATE Product_Variants SET stock_quantity = stock_quantity + @qty WHERE variant_id = @vId";
                        foreach (var item in itemsToRestore)
                        {
                            using (SqlCommand cmdRestore = new SqlCommand(restoreStockSql, conn, transaction))
                            {
                                cmdRestore.Parameters.AddWithValue("@qty", item.qty);
                                cmdRestore.Parameters.AddWithValue("@vId", item.variantId);
                                cmdRestore.ExecuteNonQuery();
                            }
                        }

                        // Xóa các bảng liên quan
                        string sqlReviews = "DELETE FROM Reviews WHERE order_id = @id";
                        using (SqlCommand cmdReviews = new SqlCommand(sqlReviews, conn, transaction)) { cmdReviews.Parameters.AddWithValue("@id", id); cmdReviews.ExecuteNonQuery(); }

                        string sqlItems = "DELETE FROM Order_Items WHERE order_id = @id";
                        using (SqlCommand cmdItems = new SqlCommand(sqlItems, conn, transaction)) { cmdItems.Parameters.AddWithValue("@id", id); cmdItems.ExecuteNonQuery(); }

                        string sqlOrder = "DELETE FROM Orders WHERE order_id = @id";
                        using (SqlCommand cmdOrder = new SqlCommand(sqlOrder, conn, transaction)) { cmdOrder.Parameters.AddWithValue("@id", id); cmdOrder.ExecuteNonQuery(); }

                        transaction.Commit();
                        TempData["SuccessMessage"] = $"Đã hoàn kho và xóa vĩnh viễn đơn hàng #{id}!";
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        TempData["ErrorMessage"] = "Lỗi hệ thống khi xóa đơn hàng: " + ex.Message;
                    }
                }
            }
            return RedirectToAction("Index");
        }
    }
}