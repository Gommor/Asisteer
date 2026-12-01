using Asisteer.Services;

namespace Asisteer.Tests;

/// <summary>Tüm örnek veriler uydurmadır: example.com, test numaraları, geçerli sağlama toplamlı sahte T.C. no.</summary>
public class PiiMaskerTests
{
    private const string TestNationalId = "10000000146";   // sağlama toplamı geçerli test numarası
    private const string Fake = "Örnek Kişi";

    [Fact]
    public void Masks_email()
    {
        var r = PiiMasker.Mask("Bana test.kisi@example.com adresinden ulaşın.");
        Assert.DoesNotContain("example.com", r.Text);
        Assert.Contains(PiiMasker.EmailMask, r.Text);
        Assert.Equal(1, r.Report.Emails);
    }

    [Theory]
    [InlineData("Tel: 0532 123 45 67")]
    [InlineData("Tel: 05321234567")]
    [InlineData("Tel: +90 532 123 45 67")]
    [InlineData("Tel: (0212) 555 12 34")]
    [InlineData("Tel: 532-123-45-67")]
    [InlineData("Tel: +49 151 2345 6789")]
    public void Masks_phone_formats(string input)
    {
        var r = PiiMasker.Mask(input);
        Assert.Contains(PiiMasker.PhoneMask, r.Text);
        Assert.DoesNotMatch(@"\d{3}[\s.\-]?\d{2}[\s.\-]?\d{2}", r.Text);
        Assert.Equal(1, r.Report.Phones);
    }

    [Fact]
    public void Masking_a_phone_keeps_the_text_around_it_intact()
    {
        var r = PiiMasker.Mask("Telefon: 0532 123 45 67\nSonraki satır");
        Assert.Equal("Telefon: [TELEFON]\nSonraki satır", r.Text);   // ayırıcı boşluk ve satır sonu yutulmaz
    }

    [Fact]
    public void Masks_national_id_only_when_checksum_is_valid()
    {
        var valid = PiiMasker.Mask($"Kimlik {TestNationalId} burada.");
        Assert.DoesNotContain(TestNationalId, valid.Text);
        Assert.Equal(1, valid.Report.NationalIds);

        var notAnId = PiiMasker.Mask("Sipariş kodu 12345678901 olarak girildi.");
        Assert.Contains("12345678901", notAnId.Text);
        Assert.Equal(0, notAnId.Report.NationalIds);
    }

    [Theory]
    [InlineData("10000000146", true)]
    [InlineData("10000000147", false)]
    [InlineData("00000000000", false)]
    [InlineData("1234", false)]
    public void National_id_checksum(string value, bool expected)
        => Assert.Equal(expected, PiiMasker.IsValidNationalId(value));

    [Fact]
    public void Masks_turkish_iban_with_and_without_spaces()
    {
        var spaced = PiiMasker.Mask("IBAN: TR33 0006 1005 1978 6457 8413 26");
        Assert.Contains(PiiMasker.IbanMask, spaced.Text);
        Assert.DoesNotContain("0006", spaced.Text);

        var compact = PiiMasker.Mask("IBAN: TR330006100519786457841326");
        Assert.Contains(PiiMasker.IbanMask, compact.Text);
        Assert.Equal(1, compact.Report.Ibans);
    }

    [Fact]
    public void Masks_links()
    {
        var r = PiiMasker.Mask("Profilim https://github.com/ornek-kisi ve www.example.com/cv ile linkedin.com/in/ornek-kisi adreslerinde.");
        Assert.DoesNotContain("ornek-kisi", r.Text);
        Assert.DoesNotContain("example.com", r.Text);
        Assert.Equal(3, r.Report.Links);
    }

    [Fact]
    public void Masks_labelled_personal_lines_but_keeps_label()
    {
        const string cv = "Doğum Tarihi: 01.01.2000\nDoğum Yeri: Örnekköy\nAdres: Örnek Mah. 1. Sk. No:1 Örnekşehir\nMedeni Hal: Bekar\nAskerlik: Tecilli\nEhliyet: B sınıfı\nBeceriler: Python, SQL";
        var r = PiiMasker.Mask(cv);
        Assert.DoesNotContain("01.01.2000", r.Text);
        Assert.DoesNotContain("Örnekköy", r.Text);
        Assert.DoesNotContain("Örnek Mah", r.Text);
        Assert.DoesNotContain("Bekar", r.Text);
        Assert.DoesNotContain("Tecilli", r.Text);
        Assert.Contains("Doğum Tarihi: " + PiiMasker.HiddenMask, r.Text);
        Assert.Contains("Beceriler: Python, SQL", r.Text);
        Assert.Equal(6, r.Report.PersonalLines);
    }

    [Fact]
    public void Masks_labelled_line_in_uppercase_turkish()
    {
        var r = PiiMasker.Mask("İKAMET: Örnek Mah. No 5\nMEDENİ HAL: Evli");
        Assert.DoesNotContain("Örnek Mah", r.Text);
        Assert.DoesNotContain("Evli", r.Text);
        Assert.Equal(2, r.Report.PersonalLines);
    }

    [Fact]
    public void Masks_known_name_word_by_word_and_turkish_case_variants()
    {
        var known = new KnownPersonalData("Işıl Örnekoğlu");
        var r = PiiMasker.Mask("Işıl Örnekoğlu staj yaptı. IŞIL ve örnekoğlu ayrıca anıldı.", known);
        Assert.DoesNotContain("Işıl", r.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("rnekoğlu", r.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(PiiMasker.NameMask, r.Text);
        Assert.DoesNotContain($"{PiiMasker.NameMask} {PiiMasker.NameMask}", r.Text);
        Assert.True(r.Report.NameHits >= 4);
    }

    [Fact]
    public void Name_is_kept_when_masking_is_switched_off()
    {
        var known = new KnownPersonalData(Fake);
        var r = PiiMasker.Mask($"{Fake} - CV, mail: kisi@example.com", known, maskKnownName: false);
        Assert.Contains("Örnek", r.Text);
        Assert.DoesNotContain("kisi@example.com", r.Text);
    }

    [Fact]
    public void Does_not_touch_word_that_only_contains_the_name()
    {
        var known = new KnownPersonalData("Ali Veli");
        var r = PiiMasker.Mask("Kalite standartları ve Valide süreçleri.", known);
        Assert.Equal("Kalite standartları ve Valide süreçleri.", r.Text);
    }

    [Fact]
    public void Masks_known_email_and_link_values()
    {
        var known = new KnownPersonalData(null, ["iletisim@example.com"], ["ornek-profil.example.com/ben"]);
        var r = PiiMasker.Mask("Bana ILETISIM@example.com ya da ornek-profil.example.com/ben üzerinden yazın.", known);
        Assert.DoesNotContain("example.com", r.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Leaves_skills_dates_and_plain_numbers_alone()
    {
        const string text = "2019-2023 yılları arasında Python, C# ve SQL kullandım. 120 saat staj, not ortalaması 3.45.";
        var r = PiiMasker.Mask(text);
        Assert.Equal(text, r.Text);
        Assert.Equal(0, r.Report.Total);
    }

    [Fact]
    public void Empty_input_gives_empty_result()
    {
        Assert.Equal("", PiiMasker.Mask(null).Text);
        Assert.Equal("", PiiMasker.Mask("").Text);
    }

    [Fact]
    public void Report_describes_counts_without_values()
    {
        var r = PiiMasker.Mask("a@example.com b@example.com 0532 123 45 67");
        var text = r.Report.Describe();
        Assert.Contains("2 e-posta", text);
        Assert.Contains("1 telefon", text);
        Assert.DoesNotContain("example.com", text);
        Assert.Equal("", new MaskReport().Describe());
    }
}
