using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace WySport.Hubs
{
    public class ChatHub : Hub
    {
        // Hàm này được gọi khi Khách hàng gửi tin nhắn cho Admin
        public async Task SendMessageToAdmin(string userId, string message)
        {
            // Bắn tin nhắn tới tất cả Admin đang online
            await Clients.Group("Admins").SendAsync("ReceiveMessageFromCustomer", userId, message);
        }

        // Hàm này được gọi khi Admin trả lời một Khách hàng cụ thể
        public async Task SendMessageToCustomer(string userId, string message)
        {
            // Chỉ bắn tin nhắn tới đúng Khách hàng có userId đó
            await Clients.Group($"Customer_{userId}").SendAsync("ReceiveMessageFromAdmin", message);
        }

        // Khách hàng hoặc Admin khi mở web lên sẽ tự động tham gia vào phòng (Group) của mình
        public async Task JoinRoom(string role, string userId)
        {
            if (role == "Admin")
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
            }
            else if (!string.IsNullOrEmpty(userId))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, $"Customer_{userId}");
            }
        }
    }
}