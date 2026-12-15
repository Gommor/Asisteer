namespace Asisteer.Services;

/// <summary>
/// Bir model çağrısı boyunca yapılan koruma işlemlerinin sayıları. Ekranda kullanıcıya gösterilir ve günlüğe
/// yazılır; hiçbir kişisel değer veya metin içermez.
/// </summary>
public sealed class LlmCallInfo
{
    public MaskReport Masked { get; } = new();
    public GuardReport Guarded { get; } = new();
    public OutputReport? Output { get; set; }

    /// <summary>Kayıtlı CV'nin metni okunamadığı için CV modele hiç gönderilmedi; yalnızca profil kullanıldı.</summary>
    public bool CvSkipped { get; set; }

    public bool PdfTruncated { get; set; }

    /// <summary>Bildirimde dosyanın adı: "CV'nin", "Özgeçmişin", "Belgenin".</summary>
    public string Document { get; init; } = "CV'nin";

    /// <summary>Kullanıcıya gösterilecek kısa bilgilendirme. Gösterilecek bir şey yoksa null.</summary>
    public string? Notice()
    {
        var parts = new List<string>();
        var masked = Masked.Describe();
        if (masked.Length > 0) parts.Add($"Modele gitmeden önce gizlenen bilgi: {masked}.");
        if (Guarded.InjectionPhrases > 0) parts.Add($"Metinlerde {Guarded.InjectionPhrases} talimat benzeri ifade çıkarıldı.");
        if (CvSkipped) parts.Add($"{Document} metni okunamadığı için dosya yapay zekâya gönderilmedi; yalnızca profil bilgileri kullanıldı. Metni okunabilen bir PDF yüklersen özgeçmiş de hesaba katılır.");
        else if (PdfTruncated) parts.Add($"{Document} yalnızca ilk {PdfText.MaxPages} sayfası ve ilk {PdfText.MaxChars:N0} karakteri okundu.");
        if (Output is { Pii.Total: > 0 } o) parts.Add($"Çıktıdaki {o.Pii.Total} kişisel bilgi silindi.");
        return parts.Count == 0 ? null : string.Join(" ", parts);
    }

    /// <summary>Günlük satırı: yalnızca sayılar.</summary>
    public string ToLogString()
        => $"masked={Masked.Total} guarded={Guarded.Total} injection={Guarded.InjectionPhrases} cvSkipped={CvSkipped} pdfTruncated={PdfTruncated}";
}

public sealed record GeminiResult<T>(T Value, LlmCallInfo Info);
