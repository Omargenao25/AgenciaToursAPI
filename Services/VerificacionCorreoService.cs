using System.Net;
using System.Net.Mail;
using System.Text.Encodings.Web;
using System.Security.Cryptography;
using System.Text;
using AgenciaToursAPI.Data;
using AgenciaToursAPI.Models;
using AgenciaToursAPI.Security;
using Microsoft.EntityFrameworkCore;

namespace AgenciaToursAPI.Services;

public sealed class VerificacionCorreoService(
    ApplicationDbContext db,
    IConfiguration config,
    ILogger<VerificacionCorreoService> logger)
{
    // La confirmación de un token ya emitido NO debe depender de SMTP ni de la URL pública.
    // Si el proveedor de correo falla después de enviar el enlace, el viajero aún puede activarse.
    public bool ConfirmacionHabilitada => config.GetValue<bool>("EmailVerification:Enabled");

    public bool Habilitado =>
        ConfirmacionHabilitada &&
        !string.IsNullOrWhiteSpace(config["Notifications:SmtpHost"]) &&
        !string.IsNullOrWhiteSpace(config["Notifications:SmtpUser"]) &&
        !string.IsNullOrWhiteSpace(config["Notifications:SmtpPassword"]) &&
        !string.IsNullOrWhiteSpace(config["Notifications:FromEmail"]) &&
        Uri.TryCreate(config["EmailVerification:PublicBaseUrl"], UriKind.Absolute, out var u) &&
        (u.Scheme == Uri.UriSchemeHttps || (u.IsLoopback && u.Scheme == Uri.UriSchemeHttp));

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public async Task EnviarSiProcedeAsync(int usuarioId, CancellationToken ct = default)
    {
        if (!Habilitado) return;
        var ahora = DateTime.UtcNow;
        var usuario = await db.Usuarios.AsNoTracking()
            .Where(u => u.Id == usuarioId && u.Rol == Roles.Cliente && !u.CorreoConfirmado)
            .Select(u => new { u.Id, u.Correo, u.Nombre }).SingleOrDefaultAsync(ct);
        if (usuario is null) return;

        // Rate limit persistente para evitar correo abusivo incluso tras reiniciar la API:
        // mínimo 2 minutos entre envíos y máximo 5 intentos por día y cuenta.
        var intentos = await db.VerificacionesCorreo.AsNoTracking()
            .Where(v => v.UsuarioId == usuario.Id && v.CreadoUtc > ahora.AddDays(-1))
            .Select(v => v.CreadoUtc).ToListAsync(ct);
        if (intentos.Count >= 5 || intentos.Any(x => x > ahora.AddMinutes(-2))) return;

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        db.VerificacionesCorreo.Add(new VerificacionCorreo
        {
            UsuarioId = usuario.Id, TokenHash = Hash(token),
            CreadoUtc = ahora, ExpiraUtc = ahora.AddMinutes(30)
        });
        await db.SaveChangesAsync(ct);

        var enlace = config["EmailVerification:PublicBaseUrl"]!.TrimEnd('/') +
            "/viajero/verificar-correo?token=" + Uri.EscapeDataString(token);
        // HTML compatible con Gmail y clientes móviles; la versión de texto
        // mantiene el enlace accesible para lectores y correos sin HTML.
        var nombre = HtmlEncoder.Default.Encode(usuario.Nombre);
        var urlSegura = HtmlEncoder.Default.Encode(enlace);
        var html = $$"""
<!doctype html>
<html lang="es">
<head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"></head>
<body style="margin:0;padding:32px 12px;background:#f0f5fa;font-family:Arial,Helvetica,sans-serif;color:#193850">
  <table role="presentation" cellpadding="0" cellspacing="0" border="0" style="width:100%;max-width:560px;margin:auto;border-collapse:collapse">
    <tr><td style="padding:25px;text-align:center;background:#103f66;color:#fff;border-radius:14px 14px 0 0">
      <div style="font-size:26px;font-weight:bold">✈ TourSmart RD</div>
      <div style="margin-top:7px;font-size:13px;color:#d6eafa">Tu próxima aventura comienza aquí</div>
    </td></tr>
    <tr><td style="padding:34px 27px;background:#fff;text-align:center">
      <div style="font-size:34px;color:#087bb9">✉</div>
      <h1 style="font-size:24px;line-height:1.3;margin:15px 0;color:#143d5b">¡Bienvenido a TourSmart RD!</h1>
      <p style="font-size:16px;line-height:1.6;text-align:left">Hola, {{nombre}}:</p>
      <p style="font-size:16px;line-height:1.65">Gracias por registrarte. Confirma tu dirección de correo electrónico para activar tu cuenta de viajero.</p>
      <table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:28px auto">
        <tr><td align="center" bgcolor="#087bb9" style="border-radius:8px">
          <a href="{{urlSegura}}" style="display:inline-block;padding:16px 29px;color:#ffffff;font-size:16px;font-weight:bold;text-decoration:none;border-radius:8px">Confirmar mi correo</a>
        </td></tr>
      </table>
      <p style="font-size:13px;line-height:1.5;color:#63768a">Este enlace caduca en 30 minutos y se puede usar una sola vez.</p>
      <p style="font-size:13px;line-height:1.6;color:#63768a">Si el botón no funciona, copia esta dirección y ábrela en tu navegador:</p>
      <p style="font-size:12px;line-height:1.6;overflow-wrap:anywhere;word-break:break-all"><a href="{{urlSegura}}" style="color:#087bb9">{{urlSegura}}</a></p>
      <hr style="border:0;border-top:1px solid #e2e9ef;margin:24px 0">
      <p style="font-size:12px;color:#63768a">Si no creaste esta cuenta, puedes ignorar este mensaje.</p>
    </td></tr>
    <tr><td style="text-align:center;padding:20px;color:#63768a;font-size:12px">© TourSmart RD · Explora República Dominicana</td></tr>
  </table>
</body>
</html>
""";
        using var mensaje = new MailMessage
        {
            From = new MailAddress(config["Notifications:FromEmail"]!, "TourSmart RD"),
            Subject = "TourSmart RD - Confirma tu correo | v5.35",
            Body = html,
            IsBodyHtml = true
        };
        mensaje.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
            "Hola " + usuario.Nombre + ",\n\nConfirma tu correo para activar tu cuenta de viajero:\n" +
            enlace + "\n\nEl enlace caduca en 30 minutos y se usa una sola vez.\n" +
            "Si no creaste esta cuenta, ignora el mensaje.\n\nTourSmart RD",
            Encoding.UTF8, "text/plain"));
        // Una parte HTML explícita permite a Gmail elegir la versión enriquecida.
        // Si solo existe AlternateView text/plain, algunos clientes priorizan ese texto.
        mensaje.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
            html, Encoding.UTF8, "text/html"));
        mensaje.To.Add(new MailAddress(usuario.Correo));
        try
        {
            using var smtp = new SmtpClient(config["Notifications:SmtpHost"]!, config.GetValue<int?>("Notifications:SmtpPort") ?? 587)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(config["Notifications:SmtpUser"], config["Notifications:SmtpPassword"]),
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout = 8000
            };
            // El timeout síncrono de SmtpClient no controla SendMailAsync.
            // Acotamos la espera para que el registro web no quede bloqueado por Gmail.
            using var limiteSmtp = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limiteSmtp.CancelAfter(TimeSpan.FromSeconds(12));
            await smtp.SendMailAsync(mensaje, limiteSmtp.Token);
            logger.LogInformation("TourSmart correo verificacion HTML v5.35 enviado por API. UsuarioId: {UsuarioId}.", usuario.Id);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("Envío de verificación excedió el límite SMTP para usuario {UsuarioId}.", usuario.Id);
        }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException or FormatException or IOException)
        {
            logger.LogWarning("Falló envío de verificación al usuario {UsuarioId}: {Tipo}.", usuario.Id, ex.GetType().Name);
        }
    }

    public async Task<bool> ConfirmarAsync(string token, CancellationToken ct)
    {
        if (!ConfirmacionHabilitada || string.IsNullOrWhiteSpace(token) ||
            !System.Text.RegularExpressions.Regex.IsMatch(token, "^[A-Fa-f0-9]{64}$"))
            return false;

        var hash = Hash(token.ToUpperInvariant());
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var registro = await db.VerificacionesCorreo
            .FromSqlInterpolated($"SELECT * FROM dbo.VerificacionesCorreo WITH (UPDLOCK, HOLDLOCK) WHERE TokenHash = {hash}")
            .SingleOrDefaultAsync(ct);
        if (registro is null || registro.ConsumidoUtc.HasValue || registro.ExpiraUtc <= DateTime.UtcNow)
            return false;
        var usuario = await db.Usuarios.SingleOrDefaultAsync(x => x.Id == registro.UsuarioId && x.Rol == Roles.Cliente, ct);
        if (usuario is null) return false;
        if (usuario.CorreoConfirmado) return false;

        usuario.CorreoConfirmado = true;
        var ahora = DateTime.UtcNow;
        await db.VerificacionesCorreo.Where(v => v.UsuarioId == usuario.Id && v.ConsumidoUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(v => v.ConsumidoUtc, ahora), ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task ReenviarAsync(string correo, CancellationToken ct)
    {
        if (!Habilitado) return;
        var usuario = await db.Usuarios.AsNoTracking()
            .Where(x => x.Rol == Roles.Cliente && !x.CorreoConfirmado && x.Correo == correo)
            .Select(x => (int?)x.Id).SingleOrDefaultAsync(ct);
        if (usuario.HasValue) await EnviarSiProcedeAsync(usuario.Value, ct);
    }
}
