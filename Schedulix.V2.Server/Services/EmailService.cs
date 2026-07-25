using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace Schedulix.V2.Server.Services
{
    public class EmailService
    {
        // Thông tin cấu hình SMTP của Google
        private const string SmtpHost = "smtp.gmail.com";
        private const int SmtpPort = 587;

        // BẠN CẦN THAY 2 DÒNG NÀY BẰNG GMAIL CỦA BẠN
        private const string SmtpUser = "lop10a3k44@gmail.com";

        // Mật khẩu ứng dụng (App Password) - Không phải mật khẩu đăng nhập Gmail
        private const string SmtpPass = "xlrpkjwghfyjbyjs";

        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            try
            {
                using var client = new SmtpClient(SmtpHost, SmtpPort)
                {
                    Credentials = new NetworkCredential(SmtpUser, SmtpPass),
                    EnableSsl = true
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(SmtpUser, "Schedulix System"),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                };
                mailMessage.To.Add(toEmail);

                // Gửi email
                await client.SendMailAsync(mailMessage);
                Console.WriteLine($"=> [EMAIL] Đã gửi mail tới: {toEmail}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=> [EMAIL ERROR] Lỗi gửi mail tới {toEmail}: {ex.Message}");
            }
        }
    }
}