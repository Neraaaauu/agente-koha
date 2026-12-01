using System.Net;
using System.Net.Mail;
using System.Text;

namespace KohaAgentMvp.Services;

public record SendBookEmailRequest(
    string Email,
    string Title,
    string? Author,
    string? Publisher,
    string? Edition,
    string? PublicationYear,
    string? CallNumber,
    string? Location,
    string? Barcode,
    string? Isbn,
    string? CoverUrl
);

public record EmailSendResult(bool Success, bool IsConfigured, string Message);

public class EmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<EmailSendResult> SendBookInfoAsync(SendBookEmailRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email) || !MailAddress.TryCreate(req.Email.Trim(), out var toAddress))
        {
            return new EmailSendResult(false, true, "Ingresa una dirección de correo electrónico válida.");
        }

        if (string.IsNullOrWhiteSpace(req.Title))
        {
            return new EmailSendResult(false, true, "No se recibió la información del libro.");
        }

        var host = _config["EmailSettings:SmtpHost"];
        var port = _config.GetValue<int>("EmailSettings:SmtpPort", 587);
        var enableSsl = _config.GetValue<bool>("EmailSettings:EnableSsl", true);
        var senderEmail = _config["EmailSettings:SenderEmail"];
        var senderPassword = _config["EmailSettings:SenderPassword"];
        var senderName = _config["EmailSettings:SenderName"] ?? "Cimabot - Biblioteca Central UABC";

        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(senderEmail) ||
            string.IsNullOrWhiteSpace(senderPassword))
        {
            return new EmailSendResult(
                false,
                false,
                "El servidor aún no tiene configurado el envío SMTP en appsettings.json."
            );
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(senderEmail, senderName, Encoding.UTF8),
                Subject = $"Ficha bibliográfica: {req.Title} — Biblioteca Central UABC",
                SubjectEncoding = Encoding.UTF8,
                Body = BuildHtmlBody(req),
                BodyEncoding = Encoding.UTF8,
                IsBodyHtml = true
            };
            message.To.Add(toAddress);

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = enableSsl,
                Credentials = new NetworkCredential(senderEmail, senderPassword),
                Timeout = 15000
            };

            await client.SendMailAsync(message);
            _logger.LogInformation("Ficha bibliográfica '{Title}' enviada a {Recipient}", req.Title, toAddress.Address);
            return new EmailSendResult(true, true, $"Ficha enviada correctamente a {toAddress.Address}.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar ficha bibliográfica por SMTP a {Recipient}", req.Email);
            return new EmailSendResult(false, true, "No se pudo enviar el correo desde el servidor. Verifica la configuración SMTP.");
        }
    }

    private static string BuildHtmlBody(SendBookEmailRequest req)
    {
        static string E(string? value, string fallback = "No especificado") =>
            WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(value) ? fallback : value.Trim());

        var coverUrl = string.IsNullOrWhiteSpace(req.CoverUrl)
            ? "https://images.unsplash.com/photo-1544716278-ca5e3f4abd8c?w=300"
            : req.CoverUrl.Trim();

        return $@"
<!DOCTYPE html>
<html lang=""es"">
<body style=""margin:0;padding:24px;background-color:#F6F8F7;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;color:#141C18;"">
  <div style=""max-width:600px;margin:0 auto;background:#FFFFFF;border:1px solid #E2E8F0;border-radius:12px;overflow:hidden;"">
    <div style=""background:#00723F;padding:18px 24px;color:#FFFFFF;"">
      <div style=""font-size:18px;font-weight:700;"">Cimabot · Biblioteca Central UABC</div>
      <div style=""font-size:12px;opacity:0.9;margin-top:2px;"">Ficha de consulta bibliográfica — Campus Mexicali</div>
    </div>

    <div style=""padding:24px;"">
      <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""border-collapse:collapse;"">
        <tr>
          <td width=""110"" valign=""top"" style=""padding-right:18px;"">
            <img src=""{WebUtility.HtmlEncode(coverUrl)}"" alt=""Portada"" width=""100"" style=""width:100px;height:auto;border-radius:6px;border:1px solid #E2E8F0;display:block;"" />
          </td>
          <td valign=""top"">
            <h2 style=""margin:0 0 8px 0;font-size:17px;line-height:1.35;color:#141C18;"">{E(req.Title)}</h2>
            <p style=""margin:4px 0;font-size:13px;color:#495750;""><strong>Autor:</strong> {E(req.Author)}</p>
            <p style=""margin:4px 0;font-size:13px;color:#495750;""><strong>Editorial:</strong> {E(req.Publisher)}</p>
            <p style=""margin:4px 0;font-size:13px;color:#495750;""><strong>Edición:</strong> {E(req.Edition, "Edición estándar")}</p>
            <p style=""margin:4px 0;font-size:13px;color:#495750;""><strong>Año:</strong> {E(req.PublicationYear)}</p>
            {(string.IsNullOrWhiteSpace(req.Isbn) ? "" : $@"<p style=""margin:4px 0;font-size:13px;color:#495750;""><strong>ISBN:</strong> {E(req.Isbn)}</p>")}
          </td>
        </tr>
      </table>

      <div style=""margin-top:20px;padding:14px 16px;background:#F1F7F4;border:1px solid #D5E5DC;border-radius:8px;"">
        <div style=""font-size:12px;color:#495750;margin-bottom:4px;"">Ubicación en biblioteca</div>
        <div style=""font-size:15px;font-weight:700;color:#00723F;"">Signatura topográfica: {E(req.CallNumber, "S/C")}</div>
        <div style=""font-size:13px;color:#141C18;margin-top:4px;"">{E(req.Location, "Estantería Central")} {(string.IsNullOrWhiteSpace(req.Barcode) ? "" : $"· Inv. {E(req.Barcode)}")}</div>
      </div>
    </div>

    <div style=""padding:14px 24px;background:#F8FAFC;border-top:1px solid #E2E8F0;font-size:11px;color:#64748B;"">
      Universidad Autónoma de Baja California · Biblioteca Central Campus Mexicali
    </div>
  </div>
</body>
</html>";
    }
}
