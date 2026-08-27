using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace WySport.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class PaymentsController : Controller
    {
        private readonly IConfiguration _configuration;

        public PaymentsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // TẠO VIEWMODEL ĐỂ CHỨA DỮ LIỆU GHÉP TỪ NHIỀU BẢNG (An toàn, không sợ lỗi Model gốc)
        public class PaymentViewModel
        {
            public int payment_id { get; set; }
            public int order_id { get; set; }
            public string payment_method { get; set; }
            public decimal amount { get; set; }
            public DateTime payment_date { get; set; }
            public string payment_status { get; set; }
            public string customer_name { get; set; }
        }

        // ==========================================================
        // 1. HIỂN THỊ DANH SÁCH THANH TOÁN
        // ==========================================================
        [HttpGet]
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Index", "Home", new { area = "" });

            List<PaymentViewModel> paymentList = new List<PaymentViewModel>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    // JOIN 3 bảng: Payments (lấy GD), Orders (lấy tiền), Users (lấy tên)
                    string sql = @"
                        SELECT 
                            p.payment_id, 
                            p.order_id, 
                            p.payment_method, 
                            o.total_amount AS amount, 
                            p.payment_date, 
                            p.payment_status,
                            u.full_name AS customer_name
                        FROM Payments p
                        LEFT JOIN Orders o ON p.order_id = o.order_id
                        LEFT JOIN Users u ON o.user_id = u.user_id
                        ORDER BY p.payment_date DESC";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                paymentList.Add(new PaymentViewModel
                                {
                                    payment_id = Convert.ToInt32(reader["payment_id"]),
                                    order_id = reader["order_id"] != DBNull.Value ? Convert.ToInt32(reader["order_id"]) : 0,
                                    payment_method = reader["payment_method"] != DBNull.Value ? reader["payment_method"].ToString() : "Khác",
                                    amount = reader["amount"] != DBNull.Value ? Convert.ToDecimal(reader["amount"]) : 0,
                                    payment_date = reader["payment_date"] != DBNull.Value ? Convert.ToDateTime(reader["payment_date"]) : DateTime.Now,
                                    payment_status = reader["payment_status"] != DBNull.Value ? reader["payment_status"].ToString() : "Chờ xử lý",
                                    customer_name = reader["customer_name"] != DBNull.Value ? reader["customer_name"].ToString() : "Khách vãng lai"
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi tải dữ liệu thanh toán: " + ex.Message;
            }

            return View(paymentList);
        }

        // ==========================================================
        // 2. CẬP NHẬT TRẠNG THÁI THANH TOÁN (ĐỒNG BỘ & KHÔI PHỤC ĐƠN)
        // ==========================================================
        [HttpGet]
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

                    // BƯỚC 1: Lấy trạng thái hiện tại của đơn hàng trước khi sửa
                    int targetOrderId = 0;
                    string currentOrderStatus = "";
                    string getInfoSql = @"
                        SELECT o.order_id, o.order_status 
                        FROM Payments p 
                        INNER JOIN Orders o ON p.order_id = o.order_id 
                        WHERE p.payment_id = @id";

                    using (SqlCommand cmdGet = new SqlCommand(getInfoSql, conn))
                    {
                        cmdGet.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader reader = cmdGet.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                targetOrderId = Convert.ToInt32(reader["order_id"]);
                                currentOrderStatus = reader["order_status"].ToString();
                            }
                        }
                    }

                    // BƯỚC 2: Cập nhật trạng thái tiền bạc vào bảng Payments
                    string sqlPayment = "UPDATE Payments SET payment_status = @status WHERE payment_id = @id";
                    using (SqlCommand cmdPay = new SqlCommand(sqlPayment, conn))
                    {
                        cmdPay.Parameters.AddWithValue("@status", newStatus);
                        cmdPay.Parameters.AddWithValue("@id", id);
                        cmdPay.ExecuteNonQuery();
                    }

                    // BƯỚC 3: XỬ LÝ ĐỒNG BỘ THÔNG MINH VÀO BẢNG ORDERS
                    if (targetOrderId > 0)
                    {
                        // TRƯỜNG HỢP 1: BÁO THẤT BẠI -> HỦY ĐƠN & HOÀN KHO
                        if (newStatus == "Thất bại" && currentOrderStatus != "Đã hủy")
                        {
                            string sqlRefundStock = @"
                                UPDATE Product_Variants 
                                SET stock_quantity = stock_quantity + oi.quantity
                                FROM Product_Variants pv
                                INNER JOIN Order_Items oi ON pv.variant_id = oi.variant_id
                                WHERE oi.order_id = @oId";
                            using (SqlCommand cmdStock = new SqlCommand(sqlRefundStock, conn))
                            {
                                cmdStock.Parameters.AddWithValue("@oId", targetOrderId);
                                cmdStock.ExecuteNonQuery();
                            }

                            string sqlCancelOrder = "UPDATE Orders SET order_status = N'Đã hủy', cancel_reason = N'Giao dịch thanh toán thất bại' WHERE order_id = @oId";
                            using (SqlCommand cmdCancel = new SqlCommand(sqlCancelOrder, conn))
                            {
                                cmdCancel.Parameters.AddWithValue("@oId", targetOrderId);
                                cmdCancel.ExecuteNonQuery();
                            }
                        }
                        // TRƯỜNG HỢP 2: LỠ HỦY RỒI NHƯNG GIỜ KHÁCH CHUYỂN KHOẢN -> KHÔI PHỤC ĐƠN & TRỪ LẠI KHO
                        else if ((newStatus == "Đã thanh toán" || newStatus == "Chờ thanh toán") && currentOrderStatus == "Đã hủy")
                        {
                            string sqlDeductStock = @"
                                UPDATE Product_Variants 
                                SET stock_quantity = stock_quantity - oi.quantity
                                FROM Product_Variants pv
                                INNER JOIN Order_Items oi ON pv.variant_id = oi.variant_id
                                WHERE oi.order_id = @oId";
                            using (SqlCommand cmdStock = new SqlCommand(sqlDeductStock, conn))
                            {
                                cmdStock.Parameters.AddWithValue("@oId", targetOrderId);
                                cmdStock.ExecuteNonQuery();
                            }

                            string targetStatus = newStatus == "Đã thanh toán" ? "Đã xác nhận" : "Chờ xử lý";
                            string sqlRestoreOrder = "UPDATE Orders SET order_status = @newOs, cancel_reason = NULL WHERE order_id = @oId";
                            using (SqlCommand cmdRestore = new SqlCommand(sqlRestoreOrder, conn))
                            {
                                cmdRestore.Parameters.AddWithValue("@newOs", targetStatus);
                                cmdRestore.Parameters.AddWithValue("@oId", targetOrderId);
                                cmdRestore.ExecuteNonQuery();
                            }
                        }
                        // TRƯỜNG HỢP 3: ĐƠN MỚI TINH VÀ KHÁCH CHUYỂN KHOẢN THÀNH CÔNG -> DUYỆT ĐƠN
                        else if (newStatus == "Đã thanh toán" && currentOrderStatus == "Chờ xử lý")
                        {
                            string sqlConfirmOrder = "UPDATE Orders SET order_status = N'Đã xác nhận' WHERE order_id = @oId";
                            using (SqlCommand cmdConfirm = new SqlCommand(sqlConfirmOrder, conn))
                            {
                                cmdConfirm.Parameters.AddWithValue("@oId", targetOrderId);
                                cmdConfirm.ExecuteNonQuery();
                            }
                        }
                    }
                }
                TempData["SuccessMessage"] = $"Đã cập nhật trạng thái giao dịch #{id} thành: {newStatus} và đồng bộ với Đơn hàng!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi cập nhật trạng thái: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ==========================================================
        // 3. XUẤT HÓA ĐƠN PDF (IN HÓA ĐƠN)
        // ==========================================================

        // 3.1 Khởi tạo cấu trúc dữ liệu cho Hóa Đơn
        public class InvoiceViewModel
        {
            public int OrderId { get; set; }
            public string CustomerName { get; set; }
            public string ShippingAddress { get; set; }
            public DateTime OrderDate { get; set; }
            public string PaymentMethod { get; set; }
            public decimal TotalAmount { get; set; }
            public List<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
        }

        public class InvoiceItem
        {
            public string ProductName { get; set; }
            public string Size { get; set; }
            public string Color { get; set; }
            public int Quantity { get; set; }
            public decimal Price { get; set; }
            public decimal Total => Quantity * Price;
        }

        // 3.2 Hàm lấy dữ liệu và hiển thị trang In
        [HttpGet]
        public IActionResult PrintInvoice(int orderId)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Index", "Home", new { area = "" });

            InvoiceViewModel invoice = new InvoiceViewModel();
            string connStr = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                // A. Lấy thông tin chung của hóa đơn
                string sqlOrder = @"
                    SELECT 
                        o.order_id, u.full_name, o.shipping_address, o.created_at, o.total_amount,
                        ISNULL(p.payment_method, N'COD') AS payment_method
                    FROM Orders o
                    LEFT JOIN Users u ON o.user_id = u.user_id
                    LEFT JOIN Payments p ON o.order_id = p.order_id
                    WHERE o.order_id = @id";

                using (SqlCommand cmd = new SqlCommand(sqlOrder, conn))
                {
                    cmd.Parameters.AddWithValue("@id", orderId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            invoice.OrderId = Convert.ToInt32(reader["order_id"]);
                            invoice.CustomerName = reader["full_name"]?.ToString() ?? "Khách vãng lai";
                            invoice.ShippingAddress = reader["shipping_address"]?.ToString();
                            invoice.OrderDate = Convert.ToDateTime(reader["created_at"]);
                            invoice.PaymentMethod = reader["payment_method"].ToString();
                            invoice.TotalAmount = Convert.ToDecimal(reader["total_amount"]);
                        }
                        else
                        {
                            return Content("Không tìm thấy đơn hàng hợp lệ!");
                        }
                    }
                }

                // B. Lấy chi tiết từng món hàng (Gom từ 3 bảng Order_Items, Variants, Products)
                string sqlItems = @"
                    SELECT 
                        pr.product_name, pv.size, pv.color, oi.quantity, oi.price_at_time
                    FROM Order_Items oi
                    LEFT JOIN Product_Variants pv ON oi.variant_id = pv.variant_id
                    LEFT JOIN Products pr ON pv.product_id = pr.product_id
                    WHERE oi.order_id = @id";

                using (SqlCommand cmd = new SqlCommand(sqlItems, conn))
                {
                    cmd.Parameters.AddWithValue("@id", orderId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            invoice.Items.Add(new InvoiceItem
                            {
                                ProductName = reader["product_name"]?.ToString() ?? "Sản phẩm đã bị xóa",
                                Size = reader["size"]?.ToString(),
                                Color = reader["color"]?.ToString(),
                                Quantity = Convert.ToInt32(reader["quantity"]),
                                Price = Convert.ToDecimal(reader["price_at_time"])
                            });
                        }
                    }
                }
            }

            return View(invoice); // Trả về giao diện Hóa đơn để In
        }
    }
}