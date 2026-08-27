using System;

namespace WySport.Models
{
    public class Article
    {
        public int article_id { get; set; }
        public string title { get; set; }
        public string content { get; set; }
        public string image_url { get; set; }
        public DateTime created_at { get; set; }
        public bool is_active { get; set; }
    }
}