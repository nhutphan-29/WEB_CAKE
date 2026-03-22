using MailKit.Net.Smtp;
using MimeKit;
using MailKit.Security; // Thêm thư viện này để dùng SecureSocketOptions

namespace CakeShop.Services {
    public static class GmailService {
        public static void sendGmail(string fromEmail, string fromName, string toEmail, string subject, string htmlBody)
        {
            using (var client = new SmtpClient())
            {
                try
                {
                    // 1. Sửa quan trọng nhất: Thêm Port 587 và StartTls
                    // Nếu 587 vẫn lỗi, hãy thử port 465 với SecureSocketOptions.SslOnConnect
                    client.Connect("smtp.gmail.com", 587, SecureSocketOptions.StartTls);

                    // 2. Tài khoản và App Password của bạn (giữ nguyên vì đã đúng)
                    client.Authenticate("nhutagile123@gmail.com", "guxi lucv jpkk pqos");

                    var message = new MimeMessage();
                    // Lưu ý: Gmail yêu cầu From email phải chính là email bạn dùng để Authenticate
                    message.From.Add(new MailboxAddress(fromName, "nhutagile123@gmail.com"));
                    message.To.Add(new MailboxAddress("", toEmail));
                    message.Subject = subject;

                    var bodyBuilder = new BodyBuilder { HtmlBody = htmlBody };
                    message.Body = bodyBuilder.ToMessageBody();

                    client.Send(message);
                }
                catch (System.Exception ex)
                {
                    // In lỗi ra Console để bạn dễ debug nếu vẫn không gửi được
                    System.Console.WriteLine("Lỗi gửi mail: " + ex.Message);
                    throw; // Đẩy lỗi ra để Controller biết
                }
                finally
                {
                    client.Disconnect(true);
                }
            }
        }
    }
}