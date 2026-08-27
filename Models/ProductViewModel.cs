namespace SportShop.Models // Lưu ý: Nếu dự án bạn tên khác, hãy đổi chữ SportShop thành tên dự án của bạn nhé
{
    public class ProductViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public decimal BasePrice { get; set; }
        public string CategoryName { get; set; }
        public string ImageUrl { get; set; }
    }
}