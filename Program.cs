var builder = WebApplication.CreateBuilder(args);

// 1. Thêm các dịch vụ cần thiết (MVC, Session và SignalR cho Chat)
builder.Services.AddControllersWithViews();
builder.Services.AddSession(); // Kích hoạt bộ nhớ tạm Session
builder.Services.AddSignalR(); // ĐÃ THÊM: Kích hoạt SignalR cho tính năng Chat Real-time

var app = builder.Build();

// 2. Cấu hình xử lý lỗi và bảo mật (chỉ chạy khi không phải môi trường Development)
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
// app.UseHttpsRedirection(); // Đã khóa lại để tránh lỗi chứng chỉ bảo mật (SSL) khi chạy cục bộ

// 3. Kích hoạt các Middleware cốt lõi
app.UseStaticFiles(); // Cho phép đọc file tĩnh (CSS, JS, Hình ảnh trong wwwroot)
app.UseRouting();     // Phân tích đường dẫn URL
app.UseSession();     // Sử dụng Session (Rất quan trọng cho việc Đăng nhập)

// 4. CẤU HÌNH ĐỊNH TUYẾN (ROUTING) & HUBS
// Ưu tiên định tuyến cho khu vực Admin trước
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
);

// Định tuyến mặc định cho trang web chính
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

// ĐÃ THÊM: Map endpoint cho ChatHub (Trạm trung chuyển tin nhắn)
app.MapHub<WySport.Hubs.ChatHub>("/chatHub");

// 5. Khởi chạy ứng dụng
app.Run();