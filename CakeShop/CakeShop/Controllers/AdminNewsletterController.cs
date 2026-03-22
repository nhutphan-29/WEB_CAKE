using CakeShop.Data;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Mail;

namespace Web.Controllers {
    public class AdminNewsletterController : Controller {
        private readonly CakeshopContext _context;
        private readonly IConfiguration _configuration;

        public AdminNewsletterController(CakeshopContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // GET: Danh sách subscribers
        public IActionResult Index()
        {
            var subscribers = _context.NewsletterSubscribers
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.NgayDangKy)
                .ToList();
            return View(subscribers);
        }

        // GET: Form gửi email
        public IActionResult SendEmail()
        {
            return View();
        }

        // POST: Gửi email marketing
        [HttpPost]
        public async Task<IActionResult> SendEmail(string subject, string body)
        {
            var subscribers = _context.NewsletterSubscribers
                .Where(x => x.IsActive)
                .Select(x => x.Email)
                .ToList();

            int successCount = 0;
            foreach (var email in subscribers)
            {
                try
                {
                    await SendMarketingEmail(email, subject, body);
                    successCount++;
                }
                catch { }
            }

            TempData["Success"] = $"Đã gửi thành công {successCount}/{subscribers.Count} email!";
            return RedirectToAction("Index");
        }

        private async Task SendMarketingEmail(string toEmail, string subject, string body)
        {
            var fromEmail = _configuration["EmailSettings:FromEmail"];
            var password = _configuration["EmailSettings:Password"];

            var message = new MailMessage();
            message.From = new MailAddress(fromEmail);
            message.To.Add(toEmail);
            message.Subject = subject;
            message.Body = body;
            message.IsBodyHtml = true;

            using (var smtp = new SmtpClient("smtp.gmail.com", 587))
            {
                smtp.Credentials = new NetworkCredential(fromEmail, password);
                smtp.EnableSsl = true;
                await smtp.SendMailAsync(message);
            }
        }
    }
}
