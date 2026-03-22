using CakeShop.Data;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Mail;
using CakeShop.Models;
using Microsoft.EntityFrameworkCore;

namespace Web.Controllers {
    public class NewsletterController : Controller {
        private readonly CakeshopContext _context;
        private readonly IConfiguration _configuration;

        public NewsletterController(CakeshopContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpPost]
        public async Task<IActionResult> Subscribe(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "Vui lòng nhập email!";
                return RedirectToAction("Index", "Home");
            }

            // Kiểm tra email đã tồn tại chưa
            var existing = _context.NewsletterSubscribers.FirstOrDefault(x => x.Email == email);
            if (existing != null)
            {
                TempData["Error"] = $"Email {email} đã đăng ký rồi! Vui lòng dùng email khác.";
                return RedirectToAction("Index", "Home");
            }

            // Lưu vào database
            var subscriber = new NewsletterSubscriber {
                Email = email,
                NgayDangKy = DateTime.Now,
                IsActive = true
            };

            _context.NewsletterSubscribers.Add(subscriber);
            await _context.SaveChangesAsync();

            // Gửi email - BỎ TRY-CATCH ĐỂ THẤY LỖI
            try
            {
                await SendWelcomeEmail(email);
                TempData["Success"] = $"✅ Đăng ký thành công! Email xác nhận đã được gửi đến <strong>{email}</strong>. Vui lòng kiểm tra hộp thư (kể cả Spam).";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"⚠️ Đã lưu email nhưng không gửi được thông báo.<br><small>Lỗi: {ex.Message}</small>";

                // Log chi tiết
                Console.WriteLine("========== EMAIL ERROR ==========");
                Console.WriteLine($"Error: {ex.Message}");
                Console.WriteLine($"Stack: {ex.StackTrace}");
                Console.WriteLine("=================================");
            }

            return RedirectToAction("Index", "Home");
        }

        // ACTION TEST EMAIL
        [HttpGet]
        public async Task<IActionResult> TestEmail()
        {
            try
            {
                var fromEmail = _configuration["EmailSettings:SenderEmail"];
                var password = _configuration["EmailSettings:Password"];

                if (string.IsNullOrEmpty(fromEmail))
                {
                    return Content("<h2 style='color:red;'>❌ LỖI: Không tìm thấy EmailSettings:SenderEmail trong appsettings.json!</h2>", "text/html");
                }

                if (string.IsNullOrEmpty(password))
                {
                    return Content("<h2 style='color:red;'>❌ LỖI: Không tìm thấy EmailSettings:Password trong appsettings.json!</h2>", "text/html");
                }

                string html = "<h2>📧 Thông tin Email Config:</h2>";
                html += $"<p><strong>Sender Email:</strong> {fromEmail}</p>";
                html += $"<p><strong>Password Length:</strong> {password.Length} ký tự</p>";
                html += "<hr><p>Đang thử gửi email test...</p>";

                var message = new MailMessage();
                message.From = new MailAddress(fromEmail, "ESSENCE Bakery Test");
                message.To.Add(fromEmail);
                message.Subject = "🧪 Test Email - " + DateTime.Now.ToString("HH:mm:ss");
                message.Body = @"
                    <div style='font-family: Arial; padding: 20px; background: #f5f5f5;'>
                        <h1 style='color: green;'>✅ Email Test Thành Công!</h1>
                        <p>Hệ thống gửi email đang hoạt động bình thường.</p>
                        <p><strong>Thời gian:</strong> " + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + @"</p>
                    </div>
                ";
                message.IsBodyHtml = true;

                using (var smtp = new SmtpClient("smtp.gmail.com", 587))
                {
                    smtp.UseDefaultCredentials = false;
                    smtp.Credentials = new NetworkCredential(fromEmail, password);
                    smtp.EnableSsl = true;
                    smtp.Timeout = 30000;
                    await smtp.SendMailAsync(message);
                }

                html += "<h2 style='color: green;'>✅ GỬI EMAIL THÀNH CÔNG!</h2>";
                html += $"<p>Email đã được gửi đến <strong>{fromEmail}</strong></p>";
                html += "<p>Vui lòng kiểm tra hộp thư của bạn (cả Spam).</p>";
                html += "<br><a href='/' style='padding: 10px 20px; background: #007bff; color: white; text-decoration: none; border-radius: 5px;'>← Quay về trang chủ</a>";

                return Content(html, "text/html");
            }
            catch (Exception ex)
            {
                string error = "<h2 style='color: red;'>❌ LỖI KHI GỬI EMAIL</h2>";
                error += $"<p><strong>Lỗi:</strong> {ex.Message}</p><hr>";
                error += "<h3>Chi tiết lỗi:</h3>";
                error += $"<pre style='background: #f5f5f5; padding: 15px; border-radius: 5px;'>{ex.StackTrace}</pre>";

                if (ex.InnerException != null)
                {
                    error += "<h3>Inner Exception:</h3>";
                    error += $"<p>{ex.InnerException.Message}</p>";
                }

                error += "<br><a href='/' style='padding: 10px 20px; background: #007bff; color: white; text-decoration: none; border-radius: 5px;'>← Quay về trang chủ</a>";

                return Content(error, "text/html");
            }
        }

        private async Task SendWelcomeEmail(string toEmail)
        {
            Console.WriteLine("=== BẮT ĐẦU GỬI EMAIL ===");

            var fromEmail = _configuration["EmailSettings:SenderEmail"];
            var password = _configuration["EmailSettings:Password"];
            var senderName = _configuration["EmailSettings:SenderName"] ?? "ESSENCE Bakery";

            Console.WriteLine($"From: {fromEmail}");
            Console.WriteLine($"To: {toEmail}");
            Console.WriteLine($"Password length: {password?.Length ?? 0}");

            if (string.IsNullOrEmpty(fromEmail) || string.IsNullOrEmpty(password))
            {
                throw new Exception("❌ Chưa cấu hình EmailSettings trong appsettings.json!");
            }

            var message = new MailMessage();
            message.From = new MailAddress(fromEmail, senderName);
            message.To.Add(toEmail);
            message.Subject = "🎂 Chào mừng bạn đến với ESSENCE!";
            message.Body = GetWelcomeEmailBody();
            message.IsBodyHtml = true;

            Console.WriteLine("Đang kết nối SMTP...");

            using (var smtp = new SmtpClient("smtp.gmail.com", 587))
            {
                smtp.UseDefaultCredentials = false;
                smtp.Credentials = new NetworkCredential(fromEmail, password);
                smtp.EnableSsl = true;
                smtp.Timeout = 30000;

                Console.WriteLine("Đang gửi email...");
                await smtp.SendMailAsync(message);
                Console.WriteLine("✅ GỬI EMAIL THÀNH CÔNG!");
            }
        }

        private string GetWelcomeEmailBody()
        {
            return @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; background: #f5f5f5; }
        .container { max-width: 600px; margin: 20px auto; background: #ffffff; }
        .header { 
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); 
            color: white; 
            padding: 40px 20px; 
            text-align: center; 
            border-radius: 10px 10px 0 0; 
        }
        .content { 
            background: #f9f9f9; 
            padding: 30px 20px; 
            border-radius: 0 0 10px 10px; 
        }
        .button { 
            display: inline-block; 
            padding: 15px 30px; 
            background: #667eea; 
            color: white !important; 
            text-decoration: none; 
            border-radius: 5px; 
            margin: 20px 0;
            font-weight: bold;
        }
        .highlight { 
            background: #fff; 
            padding: 20px; 
            border-left: 4px solid #667eea; 
            margin: 20px 0; 
            border-radius: 5px;
        }
        ul { line-height: 2; padding-left: 20px; }
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1 style='margin: 0; font-size: 32px;'>🎂 Chào mừng đến với ESSENCE!</h1>
        </div>
        <div class='content'>
            <h2 style='color: #667eea;'>Xin chào bạn yêu quý!</h2>
            <p style='font-size: 16px;'>
                Cảm ơn bạn đã đăng ký nhận tin từ <strong>ESSENCE Bakery</strong>. 
                Chúng tôi rất vui mừng chào đón bạn! 🎉
            </p>
            
            <div class='highlight'>
                <h3 style='margin-top: 0; color: #667eea;'>🎁 Ưu đãi đặc biệt cho bạn:</h3>
                <ul>
                    <li>💝 Giảm <strong>15%</strong> cho đơn hàng đầu tiên</li>
                    <li>🚚 Miễn phí ship cho đơn từ <strong>300.000đ</strong></li>
                    <li>🎂 Tặng bánh sinh nhật mini vào ngày sinh nhật</li>
                    <li>⭐ Tích điểm mỗi đơn hàng</li>
                </ul>
            </div>

            <div style='text-align: center;'>
                <a href='https://monadically-poetless-tesha.ngrok-free.dev' class='button'>
                    🛍️ KHÁM PHÁ SẢN PHẨM NGAY
                </a>
            </div>

            <h3 style='color: #667eea;'>⭐ Sản phẩm nổi bật:</h3>
            <p>🎂 <strong>Bánh kem sinh nhật</strong> - Thiết kế theo yêu cầu, tươi ngon mỗi ngày</p>
            <p>🍰 <strong>Bánh mặn & ngọt</strong> - Đa dạng hương vị, phù hợp mọi khẩu vị</p>
            <p>🌸 <strong>Hoa tươi</strong> - Trang trí hoàn hảo cho mọi dịp lễ</p>

            <hr style='margin: 30px 0; border: none; border-top: 1px solid #ddd;'>
            
            <div style='background: #fff; padding: 15px; border-radius: 5px;'>
                <p style='margin: 5px 0; color: #666;'>📧 Email: support@essence.vn</p>
                <p style='margin: 5px 0; color: #666;'>📞 Hotline: 1900-xxxx</p>
                <p style='margin: 5px 0; color: #666;'>📍 Địa chỉ: Hồ Chí Minh, Việt Nam</p>
            </div>
            
            <p style='color: #999; font-size: 12px; text-align: center; margin-top: 30px;'>
                Bạn nhận được email này vì đã đăng ký nhận tin từ ESSENCE Bakery.
            </p>
        </div>
    </div>
</body>
</html>
            ";
        }
    }
}