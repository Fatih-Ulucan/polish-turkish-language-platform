using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Options;
using TurczeZWiktoria.Models;

namespace TurczeZWiktoria.Services;

public class SmtpSettings
{
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string TutorEmail { get; set; } = string.Empty;
    public string SenderName { get; set; } = "Türkçe z Wiktorią";
    public string BlikPhone { get; set; } = "+48 780 103 523";
}

public interface IEmailNotificationService
{
    Task SendBookingConfirmationAsync(IReadOnlyList<Booking> bookings);
    Task SendPaymentConfirmedAsync(Booking booking);
}

public class SmtpEmailNotificationService : IEmailNotificationService
{
    private readonly SmtpSettings _settings;
    private readonly ILogger<SmtpEmailNotificationService> _logger;

    public SmtpEmailNotificationService(IOptions<SmtpSettings> settings, ILogger<SmtpEmailNotificationService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    private SmtpClient CreateClient()
    {
        return new SmtpClient(_settings.Host, _settings.Port)
        {
            EnableSsl = true,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            Timeout = 10000,
            Credentials = new NetworkCredential(_settings.Username, _settings.Password)
        };
    }

    public async Task SendBookingConfirmationAsync(IReadOnlyList<Booking> bookings)
    {
        if (bookings.Count == 0)
            return;

        if (string.IsNullOrWhiteSpace(_settings.Username) || string.IsNullOrWhiteSpace(_settings.Password))
        {
            _logger.LogWarning("SMTP ayarları tanımlanmamış; e-posta gönderimi atlandı.");
            return;
        }

        try
        {
            using var client = CreateClient();
            var fromAddress = new MailAddress(_settings.Username, _settings.SenderName);
            var first = bookings[0];

            var slotsRowsHtml = new StringBuilder();
            foreach (var b in bookings)
            {
                var endTime = b.StartTime.AddMinutes(b.DurationMinutes);
                slotsRowsHtml.Append($"""
                    <tr>
                        <td style="padding:10px 12px;border-bottom:1px solid #fecdd3;font-weight:600;color:#18181b;">{b.BookingDate:dd.MM.yyyy}</td>
                        <td style="padding:10px 12px;border-bottom:1px solid #fecdd3;color:#c8102e;font-weight:700;">{b.StartTime:HH:mm} – {endTime:HH:mm}</td>
                        <td style="padding:10px 12px;border-bottom:1px solid #fecdd3;color:#52525b;">{b.DurationMinutes} min</td>
                    </tr>
                """);
            }

            var tutorTarget = !string.IsNullOrWhiteSpace(_settings.TutorEmail)
                ? _settings.TutorEmail
                : _settings.Username;

            var tutorHtml = $"""
                <div style="font-family:'Segoe UI',Arial,sans-serif;background:#fff1f2;padding:24px;">
                  <div style="max-width:600px;margin:0 auto;background:#ffffff;border-radius:16px;overflow:hidden;border:1px solid #fecdd3;box-shadow:0 8px 24px rgba(200,16,46,0.08);">
                    <div style="background:#c8102e;color:#ffffff;padding:22px 28px;">
                      <div style="font-size:12px;letter-spacing:1px;text-transform:uppercase;opacity:0.9;">Türkçe z Wiktorią • Nowa Rezerwacja</div>
                      <h2 style="margin:6px 0 0;font-size:22px;">Yeni Ders Rezervasyonu ({bookings.Count} ders)</h2>
                    </div>
                    <div style="padding:24px 28px;color:#18181b;">
                      <p style="margin-top:0;font-size:15px;"><strong>{WebUtility.HtmlEncode(first.StudentName)}</strong> web sitesi üzerinden yeni bir ders rezervasyonu oluşturdu (Durum: <strong>Ödeme Bekliyor</strong>):</p>
                      <table style="width:100%;border-collapse:collapse;background:#fffafa;border-radius:10px;margin:16px 0;font-size:14px;">
                        <tr>
                          <td style="padding:8px 12px;color:#71717a;width:140px;">Öğrenci Adı:</td>
                          <td style="padding:8px 12px;font-weight:700;">{WebUtility.HtmlEncode(first.StudentName)}</td>
                        </tr>
                        <tr>
                          <td style="padding:8px 12px;color:#71717a;">E-posta:</td>
                          <td style="padding:8px 12px;"><a href="mailto:{WebUtility.HtmlEncode(first.StudentEmail)}" style="color:#c8102e;font-weight:600;">{WebUtility.HtmlEncode(first.StudentEmail)}</a></td>
                        </tr>
                        <tr>
                          <td style="padding:8px 12px;color:#71717a;">Öğrenme Hedefi:</td>
                          <td style="padding:8px 12px;font-weight:600;">{WebUtility.HtmlEncode(first.Goal)}</td>
                        </tr>
                        <tr>
                          <td style="padding:8px 12px;color:#71717a;">Not / Messenger:</td>
                          <td style="padding:8px 12px;">{WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(first.Notes) ? "-" : first.Notes)}</td>
                        </tr>
                      </table>

                      <h3 style="font-size:15px;color:#c8102e;margin:20px 0 8px;">Seçilen Tarih ve Saatler</h3>
                      <table style="width:100%;border-collapse:collapse;border:1px solid #fecdd3;font-size:14px;">
                        <thead>
                          <tr style="background:#fff1f2;text-align:left;">
                            <th style="padding:10px 12px;border-bottom:1px solid #fecdd3;">Tarih</th>
                            <th style="padding:10px 12px;border-bottom:1px solid #fecdd3;">Saat Aralığı</th>
                            <th style="padding:10px 12px;border-bottom:1px solid #fecdd3;">Süre</th>
                          </tr>
                        </thead>
                        <tbody>
                          {slotsRowsHtml}
                        </tbody>
                      </table>
                      <p style="font-size:13px;color:#52525b;margin-top:16px;">BLIK ödemesi gelince <strong>/Admin</strong> panelinden <em>Potwierdź</em> butonuna basarak öğrenciye kesin onay maili gönderebilirsin.</p>
                    </div>
                  </div>
                </div>
                """;

            var tutorMail = new MailMessage
            {
                From = fromAddress,
                Subject = $"🔔 Nowa rezerwacja (oczekuje na BLIK): {first.StudentName} ({bookings.Count} lekcji)",
                Body = tutorHtml,
                IsBodyHtml = true
            };
            tutorMail.To.Add(tutorTarget);
            await client.SendMailAsync(tutorMail);
            _logger.LogInformation("Eğitmen bilgilendirme maili gönderildi: {TutorTarget}", tutorTarget);

            if (!string.IsNullOrWhiteSpace(first.StudentEmail))
            {
                var studentHtml = $"""
                    <div style="font-family:'Segoe UI',Arial,sans-serif;background:#fff1f2;padding:24px;">
                      <div style="max-width:600px;margin:0 auto;background:#ffffff;border-radius:16px;overflow:hidden;border:1px solid #fecdd3;">
                        <div style="background:#c8102e;color:#ffffff;padding:22px 28px;">
                          <div style="font-size:12px;letter-spacing:1px;text-transform:uppercase;opacity:0.9;">PL • TR • Türkçe z Wiktorią</div>
                          <h2 style="margin:6px 0 0;font-size:22px;">Rezerwacja wstępnie przyjęta!</h2>
                        </div>
                        <div style="padding:24px 28px;color:#18181b;">
                          <p style="margin-top:0;font-size:15px;">Cześć <strong>{WebUtility.HtmlEncode(first.StudentName)}</strong>! Zarezerwowaliśmy dla Ciebie wybrany termin:</p>
                          <table style="width:100%;border-collapse:collapse;border:1px solid #fecdd3;font-size:14px;margin:16px 0;">
                            <thead>
                              <tr style="background:#fff1f2;text-align:left;">
                                <th style="padding:10px 12px;border-bottom:1px solid #fecdd3;">Data</th>
                                <th style="padding:10px 12px;border-bottom:1px solid #fecdd3;">Godzina</th>
                                <th style="padding:10px 12px;border-bottom:1px solid #fecdd3;">Długość</th>
                              </tr>
                            </thead>
                            <tbody>
                              {slotsRowsHtml}
                            </tbody>
                          </table>

                          <div style="background:#fff5f5;border:1px solid #fecdd3;border-left:4px solid #c8102e;border-radius:10px;padding:14px 16px;margin:18px 0;">
                            <div style="font-weight:700;color:#c8102e;margin-bottom:4px;">Płatność BLIK na telefon</div>
                            <p style="margin:0;font-size:14px;color:#18181b;line-height:1.5;">
                              Aby ostatecznie potwierdzić termin, wyślij płatność <strong>BLIK na telefon</strong> pod numer:<br/>
                              <span style="font-size:18px;font-weight:800;color:#c8102e;">{WebUtility.HtmlEncode(_settings.BlikPhone)}</span><br/>
                              <span style="font-size:13px;color:#52525b;">W tytule przelewu wpisz swoje imię oraz datę lekcji. Po zaksięgowaniu wpłaty otrzymasz osobny e-mail z ostatecznym potwierdzeniem.</span>
                            </p>
                          </div>

                          <p style="font-size:14px;color:#52525b;margin-bottom:0;">Do zobaczenia!<br/><strong>Wiktoria — Türkçe z Wiktorią</strong></p>
                        </div>
                      </div>
                    </div>
                    """;

                var studentMail = new MailMessage
                {
                    From = fromAddress,
                    Subject = "⏳ Wstępna rezerwacja lekcji tureckiego — Türkçe z Wiktorią",
                    Body = studentHtml,
                    IsBodyHtml = true
                };
                studentMail.To.Add(first.StudentEmail);
                await client.SendMailAsync(studentMail);
                _logger.LogInformation("Öğrenci BLIK bilgilendirme maili gönderildi: {StudentEmail}", first.StudentEmail);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Rezervasyon e-postası gönderilirken hata oluştu ({Host}:{Port})", _settings.Host, _settings.Port);
        }
    }

    public async Task SendPaymentConfirmedAsync(Booking booking)
    {
        if (string.IsNullOrWhiteSpace(booking.StudentEmail))
            return;

        if (string.IsNullOrWhiteSpace(_settings.Username) || string.IsNullOrWhiteSpace(_settings.Password))
        {
            _logger.LogWarning("SMTP ayarları tanımlanmamış; onay e-postası atlandı.");
            return;
        }

        try
        {
            using var client = CreateClient();
            var fromAddress = new MailAddress(_settings.Username, _settings.SenderName);
            var endTime = booking.StartTime.AddMinutes(booking.DurationMinutes);

            var confirmedHtml = $"""
                <div style="font-family:'Segoe UI',Arial,sans-serif;background:#fff1f2;padding:24px;">
                  <div style="max-width:600px;margin:0 auto;background:#ffffff;border-radius:16px;overflow:hidden;border:1px solid #fecdd3;">
                    <div style="background:#15803d;color:#ffffff;padding:22px 28px;">
                      <div style="font-size:12px;letter-spacing:1px;text-transform:uppercase;opacity:0.9;">PL • TR • Türkçe z Wiktorią</div>
                      <h2 style="margin:6px 0 0;font-size:22px;">✅ Płatność zaksięgowana — lekcja potwierdzona!</h2>
                    </div>
                    <div style="padding:24px 28px;color:#18181b;">
                      <p style="margin-top:0;font-size:15px;">Cześć <strong>{WebUtility.HtmlEncode(booking.StudentName)}</strong>!</p>
                      <p style="font-size:15px;">Twoja płatność została potwierdzona, a termin zajęć jest w 100% zarezerwowany dla Ciebie:</p>
                      <div style="background:#f0fdf4;border:1px solid #bbf7d0;border-radius:12px;padding:16px;margin:16px 0;font-size:15px;">
                        <div><strong>Data:</strong> {booking.BookingDate:dd.MM.yyyy}</div>
                        <div><strong>Godzina:</strong> {booking.StartTime:HH:mm} – {endTime:HH:mm} ({booking.DurationMinutes} min)</div>
                        <div><strong>Cel:</strong> {WebUtility.HtmlEncode(booking.Goal)}</div>
                      </div>
                      <p style="font-size:14px;color:#52525b;">Link do spotkania online prześlę Ci przed lekcją na e-mail lub Messenger (<strong>m.me/wika.andziak</strong>).</p>
                      <p style="font-size:14px;color:#18181b;margin-bottom:0;">Do zobaczenia na zajęciach!<br/><strong>Wiktoria — Türkçe z Wiktorią</strong></p>
                    </div>
                  </div>
                </div>
                """;

            var mail = new MailMessage
            {
                From = fromAddress,
                Subject = $"✅ Lekcja potwierdzona ({booking.BookingDate:dd.MM.yyyy} {booking.StartTime:HH:mm}) — Türkçe z Wiktorią",
                Body = confirmedHtml,
                IsBodyHtml = true
            };
            mail.To.Add(booking.StudentEmail);
            await client.SendMailAsync(mail);
            _logger.LogInformation("Ödeme onay e-postası gönderildi: {StudentEmail}", booking.StudentEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ödeme onay e-postası gönderilirken hata oluştu ({Host}:{Port})", _settings.Host, _settings.Port);
        }
    }
}