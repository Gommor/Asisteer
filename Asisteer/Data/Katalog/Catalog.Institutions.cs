using System.Text.Json;

namespace Asisteer.Data;

public static partial class Catalog
{
    /// <summary>Kurum tipi seçilince açılan listeler. Eksik ad Diğer ile yazılır.</summary>
    public static string InstitutionsByTypeJson => _institutionsByTypeJson ??= JsonSerializer.Serialize(new Dictionary<string, string[]>
    {
        [nameof(InstitutionType.University)] = Universities.ToArray(),
        [nameof(InstitutionType.ResearchInstitute)] = SortTr(ResearchInstitutes),
        [nameof(InstitutionType.PublicAgency)] = SortTr(PublicAgencies),
        [nameof(InstitutionType.NonProfit)] = SortTr(NonProfits),
        [nameof(InstitutionType.Private)] = SortTr(PrivateRd),
    });

    private static string? _institutionsByTypeJson;

    /// <summary>
    /// Özgeçmişte yazan kurum adını listedeki kayıt ve kurum tipiyle eşler. Önce üniversiteler, sonra diğer listeler
    /// denenir. Tek karşılık yoksa null; o durumda ad olduğu gibi Diğer olarak yazılır.
    /// </summary>
    public static (InstitutionType Type, string Name)? MatchInstitution(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var university = MatchUniversity(raw);
        if (university is not null) return (InstitutionType.University, university);
        foreach (var (type, names) in new[]
        {
            (InstitutionType.ResearchInstitute, ResearchInstitutes),
            (InstitutionType.PublicAgency, PublicAgencies),
            (InstitutionType.NonProfit, NonProfits),
            (InstitutionType.Private, PrivateRd),
        })
        {
            var name = Match(raw, names, []);
            if (name is not null) return (type, name);
        }
        return null;
    }

    private static string[] SortTr(string[] names) =>
        names.Distinct(StringComparer.Create(Tr, true)).OrderBy(n => n, StringComparer.Create(Tr, false)).ToArray();

    private static readonly string[] ResearchInstitutes =
    [
        "TÜBİTAK Marmara Araştırma Merkezi",
        "TÜBİTAK Bilişim ve Bilgi Güvenliği İleri Teknolojiler Araştırma Merkezi",
        "TÜBİTAK Bilişim Teknolojileri Enstitüsü",
        "TÜBİTAK İleri Teknolojiler Araştırma Enstitüsü",
        "TÜBİTAK Siber Güvenlik Enstitüsü",
        "TÜBİTAK Ulusal Elektronik ve Kriptoloji Araştırma Enstitüsü",
        "TÜBİTAK Yapay Zekâ Enstitüsü",
        "TÜBİTAK Yazılım Teknolojileri Araştırma Enstitüsü",
        "TÜBİTAK Savunma Sanayii Araştırma ve Geliştirme Enstitüsü",
        "TÜBİTAK Uzay Teknolojileri Araştırma Enstitüsü",
        "TÜBİTAK Raylı Ulaşım Teknolojileri Enstitüsü",
        "TÜBİTAK Ulusal Metroloji Enstitüsü",
        "TÜBİTAK Türkiye Sanayi Sevk ve İdare Enstitüsü",
        "TÜBİTAK Temel Bilimler Araştırma Enstitüsü",
        "TÜBİTAK Kutup Araştırmaları Enstitüsü",
        "TÜBİTAK Kimyasal, Biyolojik, Radyolojik ve Nükleer Savunma Enstitüsü",
        "TÜBİTAK Temiz Enerji, İklim Değişikliği ve Sürdürülebilirlik Araştırma Enstitüsü",
        "TÜBİTAK Ulusal Akademik Ağ ve Bilgi Merkezi",
        "TÜBİTAK Bursa Test ve Analiz Laboratuvarı",
        "TÜSEB Türkiye Kanser Enstitüsü",
        "TÜSEB Türkiye Biyoteknoloji Enstitüsü",
        "TÜSEB Türkiye Anne, Çocuk ve Ergen Sağlığı Enstitüsü",
        "TÜSEB Türkiye Halk Sağlığı ve Kronik Hastalıklar Enstitüsü",
        "TÜSEB Türkiye Geleneksel ve Tamamlayıcı Tıp Enstitüsü",
        "TÜSEB Türkiye Sağlık Hizmetleri Kalite ve Akreditasyon Enstitüsü",
        "TÜSEB Türkiye Sağlık Politikaları Enstitüsü",
        "TÜSEB Türkiye Aşı Enstitüsü",
        "TÜSEB Türkiye Sağlık Veri Araştırmaları ve Yapay Zekâ Uygulamaları Enstitüsü",
        "TÜSEB Aziz Sancar Araştırma Merkezi",
        "TENMAK Nükleer Enerji Araştırma Enstitüsü",
        "TENMAK Bor Araştırma Enstitüsü",
        "TENMAK Nadir Toprak Elementleri Araştırma Enstitüsü",
        "TENMAK Temiz Enerji Araştırma Enstitüsü",
        "TENMAK Enerji Araştırma Enstitüsü",
        "Türkiye Bilimler Akademisi",
    ];

    private static readonly string[] PublicAgencies =
    [
        "Adalet Bakanlığı",
        "Aile ve Sosyal Hizmetler Bakanlığı",
        "Çalışma ve Sosyal Güvenlik Bakanlığı",
        "Çevre, Şehircilik ve İklim Değişikliği Bakanlığı",
        "Dışişleri Bakanlığı",
        "Enerji ve Tabii Kaynaklar Bakanlığı",
        "Gençlik ve Spor Bakanlığı",
        "Hazine ve Maliye Bakanlığı",
        "İçişleri Bakanlığı",
        "Kültür ve Turizm Bakanlığı",
        "Milli Eğitim Bakanlığı",
        "Milli Savunma Bakanlığı",
        "Sağlık Bakanlığı",
        "Sanayi ve Teknoloji Bakanlığı",
        "Tarım ve Orman Bakanlığı",
        "Ticaret Bakanlığı",
        "Ulaştırma ve Altyapı Bakanlığı",
        "Yükseköğretim Kurulu",
        "Ölçme, Seçme ve Yerleştirme Merkezi",
        "Türkiye İstatistik Kurumu",
        "Türkiye Bilimsel ve Teknolojik Araştırma Kurumu",
        "Türkiye Sağlık Enstitüleri Başkanlığı",
        "Türkiye Enerji, Nükleer ve Maden Araştırma Kurumu",
        "Maden Tetkik ve Arama Genel Müdürlüğü",
        "Türk Patent ve Marka Kurumu",
        "Türk Standartları Enstitüsü",
        "KOSGEB",
        "Sosyal Güvenlik Kurumu",
        "Türkiye İş Kurumu",
        "Afet ve Acil Durum Yönetimi Başkanlığı",
        "Savunma Sanayii Başkanlığı",
        "Cumhurbaşkanlığı Strateji ve Bütçe Başkanlığı",
        "Bilgi Teknolojileri ve İletişim Kurumu",
        "Rekabet Kurumu",
        "Sermaye Piyasası Kurulu",
        "Bankacılık Düzenleme ve Denetleme Kurumu",
        "Enerji Piyasası Düzenleme Kurumu",
        "Kişisel Verileri Koruma Kurumu",
        "Radyo ve Televizyon Üst Kurulu",
        "Türkiye Cumhuriyet Merkez Bankası",
        "Türk Tarih Kurumu",
        "Türk Dil Kurumu",
        "Atatürk Kültür, Dil ve Tarih Yüksek Kurumu",
        "Yunus Emre Enstitüsü",
        "Devlet Arşivleri Başkanlığı",
        "Diyanet İşleri Başkanlığı",
        "Türkiye Radyo ve Televizyon Kurumu",
        "Göç İdaresi Başkanlığı",
        "Türkiye İnsan Hakları ve Eşitlik Kurumu",
        "Helal Akreditasyon Kurumu",
        "Nükleer Düzenleme Kurumu",
        "Kamu İhale Kurumu",
        "Sayıştay",
        "Devlet Su İşleri Genel Müdürlüğü",
        "Meteoroloji Genel Müdürlüğü",
        "Gelir İdaresi Başkanlığı",
    ];

    private static readonly string[] NonProfits =
    [
        "Türkiye Ekonomi Politikaları Araştırma Vakfı",
        "Siyaset, Ekonomi ve Toplum Araştırmaları Vakfı",
        "Ekonomi ve Dış Politika Araştırmalar Merkezi",
        "Anne Çocuk Eğitim Vakfı",
        "Türkiye Eğitim Gönüllüleri Vakfı",
        "Türkiye Eğitim Vakfı",
        "Türkiye Eğitim Derneği",
        "Vehbi Koç Vakfı",
        "Sabancı Vakfı",
        "Aydın Doğan Vakfı",
        "Suna ve İnan Kıraç Vakfı",
        "Elginkan Vakfı",
        "İstanbul Kültür Sanat Vakfı",
        "Tarih Vakfı",
        "Anadolu Kültür",
        "Türkiye İnsan Hakları Vakfı",
        "Türkiye Bilişim Vakfı",
        "Türkiye Üçüncü Sektör Vakfı",
        "Türkiye Maarif Vakfı",
        "Türkiye Aile Sağlığı ve Planlaması Vakfı",
        "Tohum Otizm Vakfı",
        "Türkiye Spastik Çocuklar Vakfı",
        "Lösemili Çocuklar Vakfı",
        "TEMA Vakfı",
        "Doğal Hayatı Koruma Vakfı",
        "Türk Kızılay",
        "Yeşilay",
        "AKUT Arama Kurtarma Derneği",
        "Darüşşafaka Cemiyeti",
        "Toplum Gönüllüleri Vakfı",
        "KAGİDER",
        "KADEM",
        "İnsani Yardım Vakfı",
        "Deniz Feneri Derneği",
        "Uluslararası Şeffaflık Derneği",
    ];

    private static readonly string[] PrivateRd =
    [
        "ASELSAN",
        "HAVELSAN",
        "ROKETSAN",
        "TUSAŞ",
        "TEI (TUSAŞ Motor Sanayii)",
        "Baykar",
        "STM Savunma Teknolojileri",
        "FNSS",
        "BMC",
        "Otokar",
        "Arçelik",
        "Vestel",
        "Beko",
        "Ford Otosan",
        "Tofaş",
        "Oyak Renault",
        "Mercedes-Benz Türk",
        "Bosch",
        "Siemens Türkiye",
        "Şişecam",
        "Tüpraş",
        "Petkim",
        "Enerjisa",
        "Turkcell",
        "Türk Telekom",
        "Vodafone Türkiye",
        "Türk Hava Yolları",
        "Pegasus",
        "Logo Yazılım",
        "Netaş",
        "Softtech",
        "KoçSistem",
        "Trendyol",
        "Hepsiburada",
        "Yemeksepeti",
        "Insider",
        "Peak Games",
        "Dream Games",
        "Gram Games",
        "TaleWorlds",
        "Eczacıbaşı",
        "Abdi İbrahim",
        "Nobel İlaç",
        "Akbank",
        "Türkiye İş Bankası",
        "Garanti BBVA",
        "Yapı Kredi",
        "QNB",
        "MilSOFT",
        "BİTES",
        "Hidromek",
        "Temsa",
    ];
}
