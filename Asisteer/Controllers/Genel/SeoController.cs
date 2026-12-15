using System.Text;
using System.Xml;
using Asisteer.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

/// <summary>Arama motorları için robots.txt ve sitemap.xml: yayındaki ilanlar ve akademisyen profilleri.</summary>
public class SeoController(AppDbContext db) : AppController
{
    [HttpGet("/robots.txt")]
    public IActionResult Robots() => Content(
        "User-agent: *\nDisallow: /ogrenci\nDisallow: /akademisyen/\nDisallow: /hesap\nDisallow: /yonetim\nDisallow: /cv/\nDisallow: /basvurular\n"
        + $"Sitemap: {Origin}/sitemap.xml\n", "text/plain", Encoding.UTF8);

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Sitemap()
    {
        var listings = await db.Listings.AsNoTracking()
            .Where(l => l.Status == ListingStatus.Published || l.Status == ListingStatus.Full)
            .Select(l => new { l.Slug, l.UpdatedAt }).ToListAsync();
        var mentors = await db.MentorProfiles.AsNoTracking()
            .Where(m => m.PublishedAt != null && m.User.DeletedAt == null && m.User.SuspendedAt == null)
            .Select(m => new { m.UserId, m.UpdatedAt }).ToListAsync();

        var sb = new StringBuilder();
        using (var w = XmlWriter.Create(sb, new XmlWriterSettings { Indent = true, Encoding = Encoding.UTF8 }))
        {
            w.WriteStartElement("urlset", "http://www.sitemaps.org/schemas/sitemap/0.9");
            void Url(string path, DateTimeOffset? modified)
            {
                w.WriteStartElement("url");
                w.WriteElementString("loc", Origin + path);
                if (modified is { } m) w.WriteElementString("lastmod", m.ToString("yyyy-MM-dd"));
                w.WriteEndElement();
            }
            Url("/", null);
            Url("/ilanlar", null);
            Url("/akademisyenler", null);
            Url("/gizlilik", null);
            foreach (var l in listings) Url($"/ilan/{l.Slug}", l.UpdatedAt);
            foreach (var m in mentors) Url($"/akademisyenler/{m.UserId}", m.UpdatedAt);
            w.WriteEndElement();
        }
        return Content(sb.ToString().Replace("encoding=\"utf-16\"", "encoding=\"utf-8\""), "application/xml", Encoding.UTF8);
    }
}
