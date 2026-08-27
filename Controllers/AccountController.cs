using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using BCrypt.Net;

namespace WySport.Controllers
{
    public class AccountController : Controller
    {
        private readonly IConfiguration _configuration;

        public AccountController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ================= XỬ LÝ ĐĂNG KÝ =================
        [HttpPost]
        public IActionResult Register(string fullname, string email, string phone, string password, string confirm_password)
        {
            if (password != confirm_password)
            {
                TempData["ErrorMessage"] = "Mật khẩu xác nhận không khớp!";
                return RedirectToAction("Index", "Home");
            }

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string checkSql = "SELECT COUNT(*) FROM Users WHERE email = @email";
                using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@email", email);
                    int count = (int)checkCmd.ExecuteScalar();
                    if (count > 0)
                    {
                        TempData["ErrorMessage"] = "Email này đã được sử dụng!";
                        return RedirectToAction("Index", "Home");
                    }
                }

                string passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
                string insertSql = "INSERT INTO Users (full_name, email, phone, password_hash, role, is_active) VALUES (@fullname, @email, @phone, @passwordHash, 'Customer', 1)";
                using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                {
                    cmd.Parameters.AddWithValue("@fullname", fullname);
                    cmd.Parameters.AddWithValue("@email", email);
                    cmd.Parameters.AddWithValue("@phone", phone ?? "");
                    cmd.Parameters.AddWithValue("@passwordHash", passwordHash);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["SuccessMessage"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Index", "Home");
        }

        // ================= XỬ LÝ ĐĂNG NHẬP =================
        [HttpPost]
        public IActionResult Login(string username, string password)
        {
            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT user_id, full_name, password_hash, role, is_active, cart_data FROM Users WHERE email = @email";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@email", username);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            bool isActive = Convert.ToBoolean(reader["is_active"]);
                            if (!isActive)
                            {
                                TempData["ErrorMessage"] = "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Admin!";
                                return RedirectToAction("Index", "Home");
                            }

                            string dbPasswordHash = reader["password_hash"].ToString();

                            if (BCrypt.Net.BCrypt.Verify(password, dbPasswordHash))
                            {
                                HttpContext.Session.SetString("UserId", reader["user_id"].ToString());
                                HttpContext.Session.SetString("FullName", reader["full_name"].ToString());
                                HttpContext.Session.SetString("Role", reader["role"].ToString());

                                string savedCart = reader["cart_data"] != DBNull.Value ? reader["cart_data"].ToString() : "";
                                if (!string.IsNullOrEmpty(savedCart))
                                {
                                    HttpContext.Session.SetString("Cart", savedCart);
                                }

                                TempData["SuccessMessage"] = "Đăng nhập thành công!";
                                return RedirectToAction("Index", "Home");
                            }
                        }
                    }
                }
            }

            TempData["ErrorMessage"] = "Sai tài khoản hoặc mật khẩu!";
            return RedirectToAction("Index", "Home");
        }

        // ================= XỬ LÝ ĐĂNG XUẤT =================
        public IActionResult Logout()
        {
            // 1. Dọn dẹp bộ nhớ Session
            HttpContext.Session.Clear();

            // 2. Hiện thông báo
            TempData["SuccessMessage"] = "Bạn đã đăng xuất thành công. Hẹn gặp lại!";

            // 3. Đá văng về sảnh chính (Lưu ý cái area = "" sẽ ép nó thoát khỏi thư mục Admin)
            return RedirectToAction("Index", "Home", new { area = "" });
        }
    }
}