namespace CakeShop.Models {
    public class NewsletterSubscriber {
        public int Id { get; set; }
        public string Email { get; set; }
        public DateTime NgayDangKy { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
