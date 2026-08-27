using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;

namespace WySport.Areas.Admin.Controllers
{
    // Class nhỏ để chứa thông tin đơn hàng hiển thị ra bảng
    public class PendingOrder
    {
        public int order_id { get; set; }
        public string customer_name { get; set; }
        public decimal total_amount { get; set; }
        public DateTime created_at { get; set; }
    }

    [Area("Admin")] // Gắn mác đây là Controller thuộc khu vực Admin
    public class HomeController : Controller
    {
        private readonly IConfiguration _configuration;

        public HomeController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            // Kiểm tra Session: Chỉ những ai có Role là "Admin" mới được vào
            var role = HttpContext.Session.GetString("Role");

            if (string.IsNullOrEmpty(role) || role != "Admin")
            {
                // Nếu chưa đăng nhập hoặc không phải Admin, đuổi về trang chủ ngoài
                TempData["ErrorMessage"] = "CẢNH BÁO: Bạn không có quyền truy cập khu vực Quản trị hệ thống!";
                return RedirectToAction("Index", "Home", new { area = "" });
            }

            // Nếu đúng là Admin, tiến hành lấy dữ liệu thống kê tự động từ Database
            string connStr = _configuration.GetConnectionString("DefaultConnection");

            decimal totalRevenue = 0;
            int totalOrders = 0;
            int totalUsers = 0;
            int totalProducts = 0;
            List<PendingOrder> recentOrders = new List<PendingOrder>(); // Chứa danh sách đơn hàng chờ duyệt

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                // 1. TỔNG DOANH THU (Cộng tiền tất cả các đơn hàng KHÔNG bị hủy)
                string sqlRev = "SELECT SUM(total_amount) FROM Orders WHERE order_status != N'Đã hủy'";
                using (SqlCommand cmd = new SqlCommand(sqlRev, conn))
                {
                    var res = cmd.ExecuteScalar();
                    if (res != DBNull.Value && res != null) totalRevenue = Convert.ToDecimal(res);
                }

                // 2. TỔNG SỐ ĐƠN HÀNG
                string sqlOrd = "SELECT COUNT(order_id) FROM Orders";
                using (SqlCommand cmd = new SqlCommand(sqlOrd, conn))
                {
                    totalOrders = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // 3. TỔNG SỐ KHÁCH HÀNG (Chỉ đếm những người có role là Customer)
                string sqlUsr = "SELECT COUNT(user_id) FROM Users WHERE role = 'Customer'";
                using (SqlCommand cmd = new SqlCommand(sqlUsr, conn))
                {
                    totalUsers = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // 4. TỔNG SỐ SẢN PHẨM ĐANG BÁN
                string sqlProd = "SELECT COUNT(product_id) FROM Products";
                using (SqlCommand cmd = new SqlCommand(sqlProd, conn))
                {
                    totalProducts = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // 5. LẤY 5 ĐƠN HÀNG "CHỜ XỬ LÝ" MỚI NHẤT
                string sqlPending = "SELECT TOP 5 order_id, shipping_address, total_amount, created_at FROM Orders WHERE order_status = N'Chờ xử lý' ORDER BY created_at DESC";
                using (SqlCommand cmd = new SqlCommand(sqlPending, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            // Trích xuất tên khách hàng từ chuỗi shipping_address (Cắt bỏ phần thừa)
                            string fullAddress = reader["shipping_address"].ToString();
                            string shortName = fullAddress.Split('|')[0].Replace("Người nhận:", "").Trim();

                            recentOrders.Add(new PendingOrder
                            {
                                order_id = Convert.ToInt32(reader["order_id"]),
                                customer_name = shortName,
                                total_amount = Convert.ToDecimal(reader["total_amount"]),
                                created_at = Convert.ToDateTime(reader["created_at"])
                            });
                        }
                    }
                }
            }

            // Gửi dữ liệu ra View bằng ViewBag
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalOrders = totalOrders;
            ViewBag.TotalUsers = totalUsers;
            ViewBag.TotalProducts = totalProducts;
            ViewBag.RecentOrders = recentOrders;

            // Cho phép xem trang Bảng điều khiển
            return View();
        }
    }
}