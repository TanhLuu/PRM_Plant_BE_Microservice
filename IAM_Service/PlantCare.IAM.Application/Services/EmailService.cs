using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using PlantCare.IAM.Domain.Entities;

namespace PlantCare.IAM.Application.Services;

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

    public Task SendExpertCredentialsAsync(string email, string fullName, string password) =>
        SendAsync(email, "Welcome to PlantCare - Expert Account Created", $@"
            <h2>Xin chào {WebUtility.HtmlEncode(fullName)},</h2>
            <p>Tài khoản Chuyên gia của bạn đã được tạo thành công!</p>
            <p><strong>Email:</strong> {WebUtility.HtmlEncode(email)}</p>
            <p><strong>Mật khẩu tạm thời:</strong> {WebUtility.HtmlEncode(password)}</p>
            <p><strong>Lưu ý:</strong> Vui lòng đăng nhập và đổi mật khẩu ngay sau khi nhận được email này.</p>
            <p>Trân trọng,<br/>Đội ngũ PlantCare</p>");

    public Task SendVerificationCodeAsync(string email, string fullName, string code, VerificationCodeType type)
    {
        var (subject, reason, ignore) = type == VerificationCodeType.Registration
            ? ("PlantCare - Xác nhận tài khoản",
               "Cảm ơn bạn đã đăng ký tài khoản tại PlantCare.",
               "Nếu bạn không yêu cầu đăng ký tài khoản, vui lòng bỏ qua email này.")
            : ("PlantCare - Mã xác nhận đặt lại mật khẩu",
               "Bạn đã yêu cầu đặt lại mật khẩu cho tài khoản PlantCare.",
               "Nếu bạn không yêu cầu đặt lại mật khẩu, vui lòng bỏ qua email này.");

        return SendAsync(email, subject, $@"
            <h2>Xin chào {WebUtility.HtmlEncode(fullName)},</h2>
            <p>{reason}</p>
            <p>Mã xác nhận của bạn là:</p>
            <div style=""font-size: 24px; font-weight: bold; letter-spacing: 8px; color: #2e7d32; margin: 20px 0;"">{code}</div>
            <p>Mã xác nhận có hiệu lực trong <strong>5 phút</strong>.</p>
            <p>{ignore}</p>
            <p>Trân trọng,<br/>Đội ngũ PlantCare</p>");
    }

    private async Task SendAsync(string to, string subject, string htmlBody)
    {
        var host = _configuration["Email:SmtpHost"];
        var username = _configuration["Email:Username"];
        var from = _configuration["Email:FromEmail"] is { Length: > 0 } address ? address : username;
        if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(from))
            throw new InvalidOperationException("Email is not configured (Email:SmtpHost, Email:Username).");

        using var client = new SmtpClient(host, int.Parse(_configuration["Email:SmtpPort"] ?? "587"))
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(username, _configuration["Email:Password"])
        };
        using var message = new MailMessage
        {
            From = new MailAddress(from, _configuration["Email:FromName"] ?? "PlantCare"),
            Subject = subject,
            IsBodyHtml = true,
            Body = htmlBody
        };
        message.To.Add(to);

        await client.SendMailAsync(message);
    }
}

/// <summary>Development only: shows what would have been emailed.</summary>
public class ConsoleEmailService : IEmailService
{
    public Task SendExpertCredentialsAsync(string email, string fullName, string password) =>
        Console.Out.WriteLineAsync($"[DEV EMAIL] To: {email} | temporary password: {password}");

    public Task SendVerificationCodeAsync(string email, string fullName, string code, VerificationCodeType type) =>
        Console.Out.WriteLineAsync($"[DEV EMAIL] To: {email} | {type} code: {code}");
}
