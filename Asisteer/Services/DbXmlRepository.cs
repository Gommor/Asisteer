using System.Xml.Linq;
using Asisteer.Data;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace Asisteer.Services;

/// <summary>
/// Data Protection anahtarlarını veritabanında tutar. Böylece uygulama yeniden başlayınca ya da birden fazla kopya
/// çalışınca oturum çerezleri geçerli kalır ve şifrelenmiş CV'ler açılabilir.
/// </summary>
public sealed class DbXmlRepository(IServiceScopeFactory scopes) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements()
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return db.DataProtectionKeys.Select(k => k.Xml).ToList()
            .Select(x => XElement.Parse(x))
            .ToList();
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.DataProtectionKeys.Add(new DataProtectionKeyRow
        {
            FriendlyName = friendlyName.Length > 200 ? friendlyName[..200] : friendlyName,
            Xml = element.ToString(SaveOptions.DisableFormatting),
        });
        db.SaveChanges();
    }
}
