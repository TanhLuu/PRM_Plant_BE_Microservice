using PlantCare.IAM.Application.DTOs.User;
using Microsoft.Extensions.Configuration;

namespace PlantCare.IAM.Application.Interfaces;

public interface IEmailService
{
    Task SendExpertCredentialsAsync(string email, string fullName, string password);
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
}
