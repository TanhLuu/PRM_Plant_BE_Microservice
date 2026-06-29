using PlantCare.IAM.Application.DTOs.User;
using PlantCare.IAM.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace PlantCare.IAM.Application.Interfaces;

public interface IEmailService
{
    Task SendExpertCredentialsAsync(string email, string fullName, string password);
    Task SendVerificationCodeAsync(string email, string fullName, string code, VerificationCodeType type);
}

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;

    public EmailService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendExpertCredentialsAsync(string email, string fullName, string password)
    {
        var smtpHost = _configuration["Email:SmtpHost"];
        var smtpPort = _configuration["Email:SmtpPort"];
        var smtpUsername = _configuration["Email:Username"];
        var smtpPassword = _configuration["Email:Password"];
        var fromEmail = _configuration["Email:FromEmail"];
        var fromName = _configuration["Email:FromName"];

        if (string.IsNullOrEmpty(smtpHost))
        {
            Console.WriteLine($"[EMAIL - DEV MODE] Sending to: {email}");
            Console.WriteLine($"[EMAIL - DEV MODE] Subject: Welcome to PlantCare - Expert Account Created");
            Console.WriteLine($"[EMAIL - DEV MODE] Password: {password}");
            return;
        }

        using var client = new System.Net.Mail.SmtpClient(smtpHost, int.Parse(smtpPort ?? "587"));
        client.EnableSsl = true;
        client.Credentials = new System.Net.NetworkCredential(smtpUsername, smtpPassword);

        var message = new System.Net.Mail.MailMessage
        {
            From = new System.Net.Mail.MailAddress(fromEmail ?? smtpUsername, fromName ?? "PlantCare"),
            Subject = "Welcome to PlantCare - Expert Account Created",
            IsBodyHtml = true,
            Body = $@"
                <h2>Xin chào {fullName},</h2>
                <p>Tài khoản Chuyên gia của bạn đã được tạo thành công!</p>
                <p><strong>Email:</strong> {email}</p>
                <p><strong>Mật khẩu tạm thời:</strong> {password}</p>
                <p><strong>Lưu ý:</strong> Vui lòng đăng nhập và đổi mật khẩu ngay sau khi nhận được email này.</p>
                <p>Trân trọng,<br/>Đội ngũ PlantCare</p>
            "
        };
        message.To.Add(email);

        await client.SendMailAsync(message);
    }

    public async Task SendVerificationCodeAsync(string email, string fullName, string code, VerificationCodeType type)
    {
        var smtpHost = _configuration["Email:SmtpHost"];
        var smtpPort = _configuration["Email:SmtpPort"];
        var smtpUsername = _configuration["Email:Username"];
        var smtpPassword = _configuration["Email:Password"];
        var fromEmail = _configuration["Email:FromEmail"];
        var fromName = _configuration["Email:FromName"];

        var subject = type == VerificationCodeType.Registration
            ? "PlantCare - Xác nhận tài khoản"
            : "PlantCare - Mã xác nhận đặt lại mật khẩu";

        var htmlBody = type == VerificationCodeType.Registration
            ? $@"
                <h2>Xin chào {fullName},</h2>
                <p>Cảm ơn bạn đã đăng ký tài khoản tại PlantCare.</p>
                <p>Mã xác nhận của bạn là:</p>
                <div style=""font-size: 24px; font-weight: bold; letter-spacing: 8px; color: #2e7d32; margin: 20px 0;"">{code}</div>
                <p>Mã xác nhận có hiệu lực trong <strong>5 phút</strong>.</p>
                <p>Nếu bạn không yêu cầu đăng ký tài khoản, vui lòng bỏ qua email này.</p>
                <p>Trân trọng,<br/>Đội ngũ PlantCare</p>"
            : $@"
                <h2>Xin chào {fullName},</h2>
                <p>Bạn đã yêu cầu đặt lại mật khẩu cho tài khoản PlantCare.</p>
                <p>Mã xác nhận của bạn là:</p>
                <div style=""font-size: 24px; font-weight: bold; letter-spacing: 8px; color: #2e7d32; margin: 20px 0;"">{code}</div>
                <p>Mã xác nhận có hiệu lực trong <strong>5 phút</strong>.</p>
                <p>Nếu bạn không yêu cầu đặt lại mật khẩu, vui lòng bỏ qua email này.</p>
                <p>Trân trọng,<br/>Đội ngũ PlantCare</p>";

        if (string.IsNullOrEmpty(smtpHost))
        {
            Console.WriteLine($"[EMAIL - DEV MODE] Sending to: {email}");
            Console.WriteLine($"[EMAIL - DEV MODE] Subject: {subject}");
            Console.WriteLine($"[EMAIL - DEV MODE] Code: {code}");
            Console.WriteLine($"[EMAIL - DEV MODE] Type: {type}");
            return;
        }

        using var client = new System.Net.Mail.SmtpClient(smtpHost, int.Parse(smtpPort ?? "587"));
        client.EnableSsl = true;
        client.Credentials = new System.Net.NetworkCredential(smtpUsername, smtpPassword);

        var message = new System.Net.Mail.MailMessage
        {
            From = new System.Net.Mail.MailAddress(fromEmail ?? smtpUsername, fromName ?? "PlantCare"),
            Subject = subject,
            IsBodyHtml = true,
            Body = htmlBody
        };
        message.To.Add(email);

        await client.SendMailAsync(message);
    }
}
