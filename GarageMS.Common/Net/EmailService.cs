using System;
using System.Net;
using System.Net.Mail;

namespace GarageMS.Common.Net
{
    /// <summary>
    /// EmailService - Gửi email (OTP, thông báo) qua SMTP.
    /// Cấu hình SMTP do BUS đọc từ SystemConfigs và truyền vào.
    /// </summary>
    public static class EmailService
    {
        public class SmtpSettings
        {
            public string Host = "smtp.gmail.com";
            public int Port = 587;
            public bool EnableSsl = true;
            public string User;
            public string Pass;
        }

        /// <summary>
        /// Gửi email qua SMTP.
        /// </summary>
        public static bool Send(SmtpSettings settings, string toEmail, string subject, string htmlBody, out string error)
        {
            error = null;
            try
            {
                using (var client = new SmtpClient(settings.Host, settings.Port))
                {
                    client.EnableSsl = settings.EnableSsl;
                    client.UseDefaultCredentials = false;
                    if (!string.IsNullOrEmpty(settings.User))
                        client.Credentials = new NetworkCredential(settings.User, settings.Pass);
                    client.Timeout = 15000;

                    var from = string.IsNullOrEmpty(settings.User) ? toEmail : settings.User;
                    using (var msg = new MailMessage(from, toEmail))
                    {
                        msg.Subject = subject;
                        msg.Body = htmlBody;
                        msg.IsBodyHtml = true;
                        msg.BodyEncoding = System.Text.Encoding.UTF8;
                        msg.SubjectEncoding = System.Text.Encoding.UTF8;
                        client.Send(msg);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Dựng nội dung email OTP dạng HTML chuyên nghiệp.
        /// </summary>
        public static string BuildOtpEmail(string customerName, string otpCode, string purpose)
        {
            string purposeText;
            switch (purpose)
            {
                case "RESET_PASSWORD": purposeText = "đặt lại mật khẩu"; break;
                case "REGISTER": purposeText = "xác nhận đăng ký tài khoản"; break;
                default: purposeText = "xác thực tài khoản"; break;
            }

            return string.Format(@"
<html><body style='font-family:Segoe UI,Arial,sans-serif;background:#f4f6f9;padding:20px;'>
  <div style='max-width:560px;margin:auto;background:#ffffff;border-radius:8px;overflow:hidden;border:1px solid #e5e7eb;'>
    <div style='background:#1e3a8a;padding:16px 24px;color:#ffffff;font-size:18px;font-weight:600;'>
      GARA MS - Xác thực {0}
    </div>
    <div style='padding:24px;color:#1f2937;'>
      <p>Xin chào <b>{1}</b>,</p>
      <p>Mã OTP của bạn để {2} là:</p>
      <div style='text-align:center;padding:20px;background:#f0f4ff;border-radius:6px;'>
        <span style='font-size:32px;font-weight:700;letter-spacing:6px;color:#1e3a8a;'>{3}</span>
      </div>
      <p style='color:#6b7280;font-size:13px;'>Mã có hiệu lực trong 10 phút. Vui lòng không chia sẻ mã này với bất kỳ ai.</p>
      <p style='color:#6b7280;font-size:12px;'>Nếu bạn không yêu cầu thao tác này, hãy bỏ qua email này.</p>
    </div>
  </div>
</body></html>", purposeText, customerName, purposeText, otpCode);
        }
    }

    /// <summary>
    /// SmsService - Thiết kế sẵn giao diện gửi SMS (cổng tích hợp nhà mạng).
    /// Hiện tại ghi log ra file (chưa nối cổng SMS thật - đánh dấu để triển khai sau).
    /// </summary>
    public static class SmsService
    {
        public static bool Send(string phoneNumber, string message, out string error)
        {
            error = null;
            try
            {
                // Ghi nhật ký SMS gửi (khi có cổng SMS sẽ gọi API nhà mạng tại đây)
                Logging.FileLogger.Info(string.Format("[SMS] To={0} | {1}", phoneNumber, message));
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static string BuildOtpSms(string otpCode)
        {
            return string.Format("Ma OTP cua ban la: {0}. Hieu luc 10 phut. GARA MS.", otpCode);
        }
    }
}
