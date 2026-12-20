using Microsoft.Extensions.Configuration;
using NexusOS.MB;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace NexusOS.Util
{
    public class MailHelpers
    {
        private readonly IConfiguration _config;

        public MailHelpers(IConfiguration config)
        {
            _config = config;
        }

        public async Task<bool> SendMail(MailModel mail)
        {
            if (mail == null) return false;

            try
            {
                var host = DataHelpers.GetString(_config!["ConfigMail:SMTPHost"]).Trim();
                var port = DataHelpers.GetInt(_config["ConfigMail:SMTPPort"]);
                var fromEmail = DataHelpers.GetString(_config["ConfigMail:FromEmail"]).Trim();
                var appPassword = DataHelpers.GetString(_config["ConfigMail:EmailPassword"]);
                var fromName = DataHelpers.GetString(_config["ConfigMail:FromName"]);
                var toEmail = DataHelpers.GetString(mail.To).Trim();

                if (string.IsNullOrWhiteSpace(host) || port is <= 0 or > 65535)
                    return false;

                if (!MailAddress.TryCreate(fromEmail, fromName, out var fromAddress) ||
                    !MailAddress.TryCreate(toEmail, out var toAddress))
                    return false;

                using (var smtpClient = new SmtpClient(host, port))
                {
                    smtpClient.EnableSsl = true;
                    smtpClient.DeliveryMethod = SmtpDeliveryMethod.Network;
                    smtpClient.UseDefaultCredentials = false;
                    smtpClient.Credentials = new NetworkCredential(fromEmail, appPassword);
                    smtpClient.Timeout = 20000;

                    using (var mailMessage = new MailMessage())
                    {
                        mailMessage.From = fromAddress;
                        mailMessage.To.Add(toAddress);
                        mailMessage.Subject = DataHelpers.GetString(mail.Subject);
                        mailMessage.Body = DataHelpers.GetString(mail.Body);
                        mailMessage.IsBodyHtml = true;
                        mailMessage.BodyEncoding = Encoding.UTF8;

                        if (mail.CC != null)
                        {
                            foreach (var cc in mail.CC)
                            {
                                var trimmedCc = cc?.Trim();
                                if (string.IsNullOrWhiteSpace(trimmedCc))
                                    continue;

                                if (!MailAddress.TryCreate(trimmedCc, out var ccAddress))
                                    return false;

                                mailMessage.CC.Add(ccAddress);
                            }
                        }

                        if (mail.BCC != null)
                        {
                            foreach (var bcc in mail.BCC)
                            {
                                var trimmedBcc = bcc?.Trim();
                                if (string.IsNullOrWhiteSpace(trimmedBcc))
                                    continue;

                                if (!MailAddress.TryCreate(trimmedBcc, out var bccAddress))
                                    return false;

                                mailMessage.Bcc.Add(bccAddress);
                            }
                        }

                        if (mail.Attachments != null)
                        {
                            foreach (var formFile in mail.Attachments)
                            {
                                if (formFile.Length > 0)
                                {
                                    var stream = formFile.OpenReadStream();
                                    var attachment = new Attachment(stream, formFile.FileName);
                                    mailMessage.Attachments.Add(attachment);
                                }
                            }
                        }

                        await smtpClient.SendMailAsync(mailMessage);
                    }
                }

                return true;
            }
            catch (Exception ex) when (ex is SmtpException or FormatException or ArgumentException or InvalidOperationException)
            {
                return false;
            }
        }
    }
}
