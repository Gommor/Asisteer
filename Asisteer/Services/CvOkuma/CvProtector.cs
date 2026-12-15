using Asisteer.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

/// <summary>
/// CV dosyaları veritabanına şifreli yazılır, okunurken çözülür. Yapay zekâya ya da yerel okumaya giden metin
/// çözülmüş PDF'ten çıkar; akış değişmez. Şifrelemeden önce kaydedilmiş CV'ler PDF imzasından tanınır ve
/// açılışta bir kez şifrelenir.
/// </summary>
public sealed class CvProtector(IDataProtectionProvider provider)
{
    private readonly IDataProtector _protector = provider.CreateProtector("Asisteer.StudentCv.v1");

    public byte[] Protect(byte[] pdf) => _protector.Protect(pdf);

    /// <summary>Kayıtlı içeriği PDF'e çevirir. Eski şifresiz kayıt olduğu gibi döner; açılamayan kayıt null.</summary>
    public byte[]? Unprotect(byte[]? stored)
    {
        if (stored is not { Length: > 0 }) return null;
        if (IsPlainPdf(stored)) return stored;
        try
        {
            return _protector.Unprotect(stored);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return null;
        }
    }

    public static bool IsPlainPdf(byte[] bytes) =>
        bytes.Length >= 5 && bytes[0] == '%' && bytes[1] == 'P' && bytes[2] == 'D' && bytes[3] == 'F' && bytes[4] == '-';

    /// <summary>Şifresiz kalmış eski CV'leri şifreler. Açılışta çağrılır; şifrelenecek kayıt yoksa bir sorgu yapar.</summary>
    public async Task<int> EncryptLegacyAsync(AppDbContext db, CancellationToken ct = default)
    {
        var count = 0;
        var ids = await db.StudentCvs.AsNoTracking().Select(c => c.UserId).ToListAsync(ct);
        foreach (var id in ids)
        {
            var row = await db.StudentCvs.FirstAsync(c => c.UserId == id, ct);
            if (!IsPlainPdf(row.Content)) continue;
            row.Content = Protect(row.Content);
            await db.SaveChangesAsync(ct);
            count++;
        }
        return count;
    }
}
