namespace Asisteer.Services;

/// <summary>
/// Eşleştirme motorunun bütün sayısal değerleri tek yerde. Yöntemler literatürden gelir (belge Tablo 7); buradaki
/// sayılar proje ekibinin belirlediği başlangıç değerleridir (belge Tablo 8). Her biri test kümesinin ayar bölümünde
/// ayarlanır; son değerler ve duyarlılık raporlanır. Değer değişince <see cref="EngineVersion"/> artırılır ve
/// saklanan eşleşmeler yeniden hesaplanır.
/// </summary>
public sealed record FitWeights
{
    /// <summary>Saklanan eşleşmenin hangi motor ve ağırlıklarla hesaplandığı.</summary>
    public string EngineVersion { get; init; } = "2.6.3"; // 2.1: BroaderCap; 2.2: ceza yalnızca F1'e, 0,75; 2.3: saat çarpanı (17.12); 2.4: kardeş sınırı, oranlı ceza, "hiç gerekli yok" tavanı, metinde eş anlam (18.12); 2.4.1: tireli beceri adları parçalanır (18.12); 2.4.2: tez F3'ten çıktı, F3 adı "Düzey ve bölüm" (19.12); 2.5: F3 yok, F2 profil uyumu, ağırlıklar 0,55/0,30/0,15 (20.12); 2.6: araç adlarında anlamsal en çok 0,45; genel beceriden araç en çok 0,4, iki+ kademe konu 0,5 (20.12); 2.6.1: profil uyumu satırı; iki+ kademe genel beceri konu için de eksik (0,4), görünmeyen ara kavramlar kademe sayılmaz; 2.6.2: profil uyumunda bölüm/eğitim alanı yok, metni olmayan profilde 0,5, açıklama başlık başlık; 2.6.3: genel/yakın beceri satırı neden tam sayılmadığını söyler

    // ---- Özellik ağırlıkları (Tablo 8: 0,50 / 0,20 / 0,15 / 0,15; 2.5'ten beri F3 yok: 0,55 / 0,30 / 0,15, kullanıcı kararı 20.12)
    /// <summary>F1 Gereksinim karşılama. Becerinin ana belirleyici olması [1, 28, 29, 55].</summary>
    public double WRequirements { get; init; } = 0.55;
    /// <summary>F2 Konu ve ilgi uyumu (SBERT).</summary>
    public double WTopic { get; init; } = 0.30;
    /// <summary>F3 Düzey ve bölüm. 2.5'ten beri yalnızca <see cref="ProfileFit"/> kapalıyken (karşılaştırma için).</summary>
    public double WBackground { get; init; } = 0.15;
    /// <summary>F4 Koşullar: saat ve mesafe.</summary>
    public double WConditions { get; init; } = 0.15;

    // ---- Gereksinim düzeyi (Tablo 8)
    /// <summary>Gerekli : Tercih edilen = 2 : 1. Kaynaklar iki düzey öngörür, oranı vermez; 1,5 / 2 / 3 denenir.</summary>
    public double RequiredWeight { get; init; } = 2;
    public double PreferredWeight { get; init; } = 1;
    /// <summary>
    /// Karşılanmayan her Gerekli gereksinim için çarpan (Indeed'in olmazsa olmaz fikri [56]); 0,4–0,8 denenir.
    /// Yalnızca gereksinim puanını (F1) çarpar: eksik beceri konu, deneyim ve koşul puanını silmez. 2.1'de bütün
    /// puanı 0,6 ile çarpıyordu; 4 gerekliden 3'ü olan ilan Az uyumlu çıkıyordu (kullanıcı kararı 17.12).
    /// </summary>
    /// <remarks>2.4'ten beri yalnızca <see cref="PenaltyByRatio"/> kapalıyken kullanılır.</remarks>
    public double MissingPenalty { get; init; } = 0.75;
    /// <summary>m(r) bundan küçükse gereksinim karşılanmadı sayılır (yarıdan az).</summary>
    public double MissingBelow { get; init; } = 0.5;
    /// <summary>m(r) en az buysa "tam karşılandı" (✓) gösterilir; arası "kısmen" (~). Yalnızca gösterim.</summary>
    public double FullAt { get; init; } = 0.85;

    // ---- Eşleştiriciler
    /// <summary>
    /// Wu–Palmer eşiği τ_onto: altındaki benzerlik 0 sayılır. Belgede başlangıç 0,5 yazıyordu; ağaçta aynı grubun kardeşleri
    /// (Python–SQL, Bilgisayarla görü–Doğal dil işleme) 0,67–0,75 aldığı için başlangıç 0,75 seçildi. Ayar: 0,5–0,8.
    /// </summary>
    public double OntologyMin { get; init; } = 0.75;

    /// <summary>
    /// Adayda yalnızca daha genel beceri varsa (Derin öğrenme → istenen PyTorch) üst sınır: genel beceri belirli bir aracı
    /// bildiğini kanıtlamaz, "kısmen" sayılır (MissingBelow ile FullAt arasında). Ters yön (Keras → Derin öğrenme) sınırsızdır.
    /// </summary>
    public double BroaderCap { get; init; } = 0.6;
    /// <summary>
    /// İstenen bir KONU, adaydaki genel beceriden iki ya da daha çok kademe aşağıdaysa (Yapay zeka → Derin öğrenme) üst sınır:
    /// 0,4 = eksik. Bir kademe (Yapay zeka → Makine öğrenmesi) <see cref="BroaderCap"/> ile kısmen kalır. Kademeler yalnızca
    /// katalogdaki becerilerle sayılır (Optimizasyon → Doğrusal programlama bir kademe). Kullanıcı kararı 20.12, motor 2.6.1
    /// (2.6'da 0,5 = en zayıf kısmen idi).
    /// </summary>
    public double BroaderFarCap { get; init; } = 0.4;
    /// <summary>
    /// İstenen bir ARAÇ (<see cref="SkillOntology.IsNamedTool"/>: PyTorch, OpenFOAM, Gurobi) adaydaki genel beceriden geliyorsa,
    /// kademe ne olursa olsun üst sınır 0,4 = eksik: alanı bilmek aracı kullandığını göstermez (kullanıcı kararı 20.12, motor 2.6).
    /// </summary>
    public double BroaderToolCap { get; init; } = 0.4;
    /// <summary>
    /// Aday ile istenen beceri aynı üst kavramın kardeşiyse (React → istenen Angular, Stata → SAS) üst sınır: benzer aracı bilmek
    /// istenen aracı bildiğini göstermez. 0,45 &lt; MissingBelow: Gerekli ise eksik sayılır (cezaya girer), ama küçük bir katkı ve
    /// "yakın beceri var" açıklaması kalır. 0,6 ve 0,45 denendi; 0,45 yargıçla daha uyumlu (kullanıcı kararı 18.12); 1 = sınır yok.
    /// </summary>
    public double SiblingCap { get; init; } = 0.45;
    /// <summary>
    /// Etiket tavanları (kullanıcı kararı 18.12). Gerekli becerilerin hiçbiri karşılanmıyorsa puan "Kısmen uyumlu" sınırının
    /// altına iner (konu, deneyim ve koşullar tek başına öneriye sokmaz); <see cref="MissingForGoodCap"/> ya da daha fazla
    /// Gerekli eksikse puan "Uyumlu" sınırının altında kalır.
    /// </summary>
    public bool UseBandCaps { get; init; } = true;
    /// <summary>"Uyumlu" tavanı açık mı; kapalıysa eksik gerekliler yalnızca ceza ile (puan üzerinden) etkiler.</summary>
    public bool UseGoodCap { get; init; } = false;
    public int MissingForGoodCap { get; init; } = 2;
    /// <summary>"Uyumlu" tavanı ayrıca eksik oranı en az bu kadarsa uygulanır (7 gerekliden 2 eksik tavana takılmasın); 0 = oran bakılmaz.</summary>
    public double GoodCapRatio { get; init; } = 0;
    /// <summary>
    /// Ceza eksik SAYISI yerine eksik ORANIYLA: C = 1 − <see cref="RatioPenalty"/> · (eksik Gerekli / tüm Gerekli).
    /// 3 gerekliden 2'si eksik ile 7'den 2'si eksik aynı cezayı almaz (kullanıcı sorusu 18.12).
    /// </summary>
    /// 2.4: üslü biçim β=1, yani C = karşılanan Gerekli oranı; "Uyumlu" tavanı kapalı (kullanıcı kararı 18.12). Rapor profillerinde
    /// tavanla etiket uyumu 0,930/%80, β=1 ile 0,916/%78, doğrusal α=0,9 ile 0,900/%76; ana küme tavanla aynı. Tavan gerekli sayısına
    /// bakmadığı için (7'den 2 eksik = 3'ten 2 eksik) tasarım gereği oranlı ceza seçildi.
    public bool PenaltyByRatio { get; init; } = true;
    public double RatioPenalty { get; init; } = 0.9;
    /// <summary>0 değilse üslü oran: C = (1 − eksik/tüm)^RatioPower; doğrusal α kullanılmaz. 2.4 varsayılanı 1.</summary>
    public double RatioPower { get; init; } = 1;
    /// <summary>Gereksinim, aday metinlerinde (proje, deneyim, tez) yalnızca adıyla değil eş anlamlarıyla da aranır (18.12).</summary>
    public bool UseTextAliases { get; init; } = true;
    /// <summary>Anlamsal eşleşmenin üst sınırı: açık beceri metinden çıkarılandan üstün olmalı [55]; 0,6–0,8 denenir.</summary>
    public double SemanticCap { get; init; } = 0.7;
    /// <summary>
    /// İstenen beceri bir araç ya da ürün adıysa (PyTorch, FastAPI, SQL; <see cref="SkillOntology.IsNamedTool"/>) anlamsal üst sınır.
    /// Adı geçmeyen bir cümlenin anlamca yakın olması o aracı kullandığını göstermez; 0,45 &lt; MissingBelow (kullanıcı kararı 20.12,
    /// motor 2.6). 1 = <see cref="SemanticCap"/> geçerli.
    /// </summary>
    public double ToolSemanticCap { get; init; } = 0.45;
    /// <summary>Kosinüs eşikleri τ_alt, τ_üst (gereksinim ↔ kanıt). Modele göre ayarlanır.</summary>
    public double SemanticLow { get; init; } = 0.45;
    public double SemanticHigh { get; init; } = 0.80;
    /// <summary>Kosinüs eşikleri (ilan konusu ↔ ilgi alanı, F2 ve ilgili eğitim). Modele göre ayarlanır.</summary>
    public double TopicLow { get; init; } = 0.20;
    public double TopicHigh { get; init; } = 0.65;

    /// <summary>
    /// Saat çarpanı: puan · (öğrencinin saati / ilanın saati)^γ, en çok 1. İlanın istediği süreyi ayıramayan öğrenci
    /// işi yürütemez; bu yüzden açık bütün puanı küçültür (2.2'de yalnızca F4'ün yarısıydı, en çok 7,5 puan).
    /// Pilot yargıç etiketleri (yakın çift kümesi): +14 saatte ortalama 0,85 / 3, motor 82,5 (kullanıcı kararı 17.12).
    /// γ = 0 kapatır; ayar 0 / 0,5 / 1 / 1,5 / 2.
    /// </summary>
    public double HoursPower { get; init; } = 0.75; // 2.4: 1 → 0,75, ayar profillerinde en iyi (kullanıcı kararı 18.12)
    /// <summary>Saat F4'te de sayılsın mı (2.3'te hem F4 hem S; çift sayım). Kapalıysa F4 = yalnızca konum. 2.4: kapalı (kullanıcı kararı 18.12).</summary>
    public bool HoursInConditions { get; init; } = false;

    // ---- Koşullar
    /// <summary>Mesafe ölçeği λ (km): mesafe puanı exp(−km/λ). Hibritte 150, yerinde 90 (günlük gidip gelme).</summary>
    public double LambdaHybridKm { get; init; } = 150;
    public double LambdaOnSiteKm { get; init; } = 90;

    // ---- Gösterim (Tablo 8: etiket ve Güçlü/Orta/Zayıf sınırları; etiketlerle uyuma göre ayarlanır)
    public double BandVeryGood { get; init; } = 75;
    public double BandGood { get; init; } = 55;
    public double BandWeak { get; init; } = 35;
    public double StrengthStrong { get; init; } = 0.75;
    public double StrengthMedium { get; init; } = 0.45;

    // ---- Profil uyumu (2.5, kullanıcı kararı 20.12; seçim: sonuc/d25_karsilastirma.md)
    /// <summary>
    /// Açıksa F3 (düzey ve bölüm) puana girmez; düzey ve bölüm yalnızca kesin koşuldur. F2 "profil uyumu" olur:
    /// ilanın konusu profilin bütün metinleriyle (hedef, tanıtım, tez, proje, deneyim, eğitim alanı) karşılaştırılır
    /// ve en yakın <see cref="ProfileTopK"/> metnin ortalaması alınır. Deneyim süresi ("en az X ay") puana
    /// girmez: sitede girilecek alanı yok (kullanıcı kararı 20.12).
    /// </summary>
    public bool ProfileFit { get; init; } = true;
    public int ProfileTopK { get; init; } = 1;
    /// <summary>İlan metni: başlık ve açıklamanın ilk N cümlesi (0 = bütün açıklama).</summary>
    public int ProfileListingSentences { get; init; } = 0;
    /// <summary>
    /// Eğitim alanı ve bölüm de profil metinlerine katılsın mı. 2.6.2'den beri hayır: önerilen ilanlar zaten bölüme açık,
    /// bölüm en yakın metin çıkıp açıklamayı boşaltıyordu; dört kümede hiçbir etiket değişmedi (kullanıcı kararı 20.12).
    /// </summary>
    public bool ProfileIncludeEducation { get; init; } = false;
    /// <summary>Profil uyumu kosinüs eşikleri; boşsa konu eşikleri. Modele özgü (turkish-e5: 0,30 / 0,55).</summary>
    public double? ProfileLow { get; init; }
    public double? ProfileHigh { get; init; }

    // ---- Ablasyon (değerlendirme aracı için; sitede hepsi açık)
    public bool UseExact { get; init; } = true;
    public bool UseOntology { get; init; } = true;
    public bool UseSemantic { get; init; } = true;
    public bool UseTopic { get; init; } = true;
    public bool UsePenalty { get; init; } = true;

    public static FitWeights Default { get; } = new();

    /// <summary>Modelin kendi eşikleri varsa onlarla (kosinüs aralığı modele göre değişir).</summary>
    public FitWeights ForModel(ModelThresholds? t) => t is null ? this : this with
    {
        SemanticLow = t.SemanticLow ?? SemanticLow,
        SemanticHigh = t.SemanticHigh ?? SemanticHigh,
        TopicLow = t.TopicLow ?? TopicLow,
        TopicHigh = t.TopicHigh ?? TopicHigh,
        ProfileLow = t.ProfileLow ?? ProfileLow,
        ProfileHigh = t.ProfileHigh ?? ProfileHigh,
    };
}
