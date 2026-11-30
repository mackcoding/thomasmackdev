using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;


namespace thomasmack.dev.Backend
{
    public class EmailService(IOptions<SmtpSettings> opts) : IEmailService
    {
        private readonly SmtpSettings _settings = opts.Value;

        public async Task SendAsync(string name, string from, string subject, string body)
        {
            if (string.IsNullOrWhiteSpace(from))
                throw new ArgumentException("Sender address is required.", nameof(from));

            var message = new MimeMessage();

            // Send from our own address and reply to the visitor: sending "From"
            // the visitor's address fails their domain's SPF/DMARC.
            message.From.Add(new MailboxAddress(_settings.Name, _settings.Email));
            message.ReplyTo.Add(new MailboxAddress(name, from));
            message.To.Clear();
            message.To.Add(new MailboxAddress(_settings.Name, _settings.SendTo));

            message.Subject = subject;
            message.Body = new BodyBuilder { TextBody = body }
                              .ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(
                _settings.Hostname,
                _settings.Port,
                _settings.UseSsl
                    ? MailKit.Security.SecureSocketOptions.SslOnConnect
                    : MailKit.Security.SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(_settings.Username, _settings.Password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }
}

