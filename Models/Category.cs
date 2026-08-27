namespace WySport.Models
{
    public class Category
    {
        public int category_id { get; set; }
        public string category_name { get; set; }
        public string description { get; set; }
        public string image_url { get; set; } // Dòng mới thêm để lưu ảnh
    }
}