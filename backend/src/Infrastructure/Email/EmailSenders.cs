using DevMania.Application.Abstractions;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace DevMania.Infrastructure.Email;

/// <summary>
/// Configuração SMTP (seção "Smtp", Apêndice A.2). Usuário e senha vêm de user-secrets ou das
/// variáveis Smtp__User e Smtp__Password.
/// </summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? User { get; set; }
    public string? Password { get; set; }
    public string From { get; set; } = "DevMania <nao-responda@devmania.dev>";

    /// <summary>StartTls na porta 587 (padrão), SslOnConnect na 465.</summary>
    public bool UseSslOnConnect { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);
}

public sealed class SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var settings = options.Value;

        var mime = new MimeMessage();
        mime.From.Add(MailboxAddress.Parse(settings.From));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;
        mime.Body = new BodyBuilder { TextBody = message.TextBody, HtmlBody = message.HtmlBody }.ToMessageBody();

        if (!settings.IsConfigured)
        {
            throw new InvalidOperationException("SMTP não configurado: defina Smtp:Host (variável Smtp__Host).");
        }

        using var client = new SmtpClient();
        var security = settings.UseSslOnConnect ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        await client.ConnectAsync(settings.Host!, settings.Port, security, cancellationToken);

        if (!string.IsNullOrEmpty(settings.User))
        {
            await client.AuthenticateAsync(settings.User, settings.Password ?? string.Empty, cancellationToken);
        }

        // MailKit 5: o envio recebe um ISendRequest em vez da mensagem direto.
        await client.SendAsync(new SendRequest(mime), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
        logger.LogInformation("E-mail \"{Subject}\" enviado", message.Subject);
    }
}

/// <summary>
/// Usado no Development quando não há SMTP configurado: escreve o e-mail no log, para o código
/// de verificação aparecer no console da API. Nunca é registrado em homologação ou produção.
/// </summary>
public sealed class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        logger.LogWarning("SMTP não configurado. E-mail para {To} | {Subject}\n{Body}", message.To, message.Subject, message.TextBody);
        return Task.CompletedTask;
    }
}
