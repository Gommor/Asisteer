using Microsoft.AspNetCore.Http.Features;

namespace Asisteer.Services;

/// <summary>
/// Arayüz dili seçimi (Türkçe varsayılan, İngilizce isteğe bağlı) ve İngilizce isteklerde sayfa çıktısını
/// <see cref="ArayuzCeviri"/> ile çeviren ara katman. Seçim "asisteer_dil" çerezinde tutulur; /dil/en ve /dil/tr değiştirir.
/// Türkçe isteklerde hiçbir şey yapılmaz.
/// </summary>
public static class ArayuzDili
{
    public const string Cookie = "asisteer_dil";

    public static bool IsEnglish(HttpContext ctx) => ctx.Request.Cookies[Cookie] == "en";

    /// <summary>Dil değiştirme bağlantısı: şu anki sayfaya geri döner.</summary>
    public static string SwitchHref(HttpContext ctx, string lang)
        => "/dil/" + lang + "?r=" + Uri.EscapeDataString(ctx.Request.Path + ctx.Request.QueryString);

    public static WebApplication UseArayuzDili(this WebApplication app)
    {
        var ceviri = app.Services.GetRequiredService<ArayuzCeviri>();

        app.Use(async (ctx, next) =>
        {
            var path = ctx.Request.Path.Value ?? "";
            var jsEn = path.EndsWith(".js", StringComparison.OrdinalIgnoreCase) && ctx.Request.Query["dil"] == "en";
            if (!jsEn && (!IsEnglish(ctx) || Path.HasExtension(path) || path.StartsWith("/saglik", StringComparison.Ordinal)))
            {
                await next();
                return;
            }
            if (jsEn) ctx.Request.Headers.AcceptEncoding = "identity"; // sıkıştırılmış ön sürüm gelmesin

            var original = ctx.Features.Get<IHttpResponseBodyFeature>()!;
            using var buffer = new MemoryStream();
            var capture = new StreamResponseBodyFeature(buffer);
            ctx.Features.Set<IHttpResponseBodyFeature>(capture);
            try
            {
                await next();
                await capture.CompleteAsync();
            }
            finally
            {
                ctx.Features.Set(original);
            }

            var type = ctx.Response.ContentType ?? "";
            var rewrite = buffer.Length > 0 && !ctx.Response.Headers.ContainsKey("Content-Encoding")
                && (jsEn ? type.Contains("javascript", StringComparison.OrdinalIgnoreCase) : type.StartsWith("text/html", StringComparison.OrdinalIgnoreCase));
            if (!rewrite)
            {
                buffer.Position = 0;
                await buffer.CopyToAsync(original.Stream);
                return;
            }
            var text = System.Text.Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
            var bytes = System.Text.Encoding.UTF8.GetBytes(jsEn ? ceviri.Js(text) : ceviri.Html(text));
            ctx.Response.ContentLength = bytes.Length;
            if (jsEn) ctx.Response.Headers.ETag = default;
            await original.Stream.WriteAsync(bytes);
        });

        app.MapGet("/dil/{kod}", (string kod, string? r, HttpContext ctx) =>
        {
            var lang = kod == "en" ? "en" : "tr";
            ctx.Response.Cookies.Append(Cookie, lang, new CookieOptions
            {
                MaxAge = TimeSpan.FromDays(365),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = ctx.Request.IsHttps,
            });
            var back = !string.IsNullOrEmpty(r) && r.StartsWith('/') && !r.StartsWith("//") && !r.StartsWith("/\\") ? r : "/";
            return Results.LocalRedirect(back);
        });

        if (app.Environment.IsDevelopment() && ceviri.Misses is not null)
            app.MapGet("/dil/eksikler", () => Results.Text(string.Join("\n",
                ceviri.Misses.OrderByDescending(x => x.Value).Select(x => x.Key)), "text/plain; charset=utf-8"));

        return app;
    }
}
