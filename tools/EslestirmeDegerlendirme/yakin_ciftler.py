# Yakın çift kümesi (veri_yakin/): her profilin kendisine uyan ilanından kontrollü kopyalar.
# Amaç: motorun ağırlık, ceza ve sınırlarının etkili olduğu orta bölgeye (35-75) düşen, kararı zor çiftler.
# Profiller veri/profiller.json'daki mühendislik öğrencileridir. Kopyalar bütün bu profillerle puanlanır;
# etiketlenecek çiftler (ciftler.csv) motor puanına göre katmanlı seçilir (cift_sec.py).
# Hangi kopyada ne değiştiği veri_yakin/degisiklikler.csv'de; etiketleyiciye gösterilmez.
# Çalıştırma: python yakin_ciftler.py   (araç klasöründen)
import copy, csv, json, random, re

random.seed(20261217)
profiles = json.load(open('veri/profiller.json', encoding='utf-8'))
listings = {l['id']: l for l in json.load(open('veri/ilanlar.json', encoding='utf-8'))}

# profil, temel ilan, öğrencinin sahip olduğu Gerekli beceri X (ve X2), X için yakın beceri,
# iki ilgisiz (aynı alan ama başka iş) beceri, başka konu (başlık, açıklama), uzak şehir.
B = [
 ("P01","I01","Python","Derin öğrenme","Makine öğrenmesi","Doğal dil işleme","SQL",
  "E-ticaret ürün yorumlarının derin öğrenmeyle sınıflandırılması",
  "Bir çevrimiçi mağazanın Türkçe ürün yorumlarını şikâyet türüne göre sınıflandıran bir model geliştireceğiz. Öğrenci yorumların temizlenmesi, model eğitimi ve hata analizinde çalışacak.","Erzurum"),
 ("P02","I03","React","PostgreSQL","Angular","Unity","MATLAB",
  "Kütüphane için ödünç alma ve rezervasyon sistemi",
  "Üniversite kütüphanesinin kitap ödünç alma, rezervasyon ve gecikme bildirimlerini yöneten bir web uygulaması yazılacak. Öğrenci arka uç uç noktaları ve yönetim ekranlarını geliştirecek.","Van"),
 ("P03","I02","Python",None,"R","Unity","SAP",
  "Belediye çağrı merkezi kayıtlarında konu sınıflandırma",
  "Belediyeye gelen vatandaş başvuru metinlerini konularına göre ayıran bir sistem kurulacak. Öğrenci veri hazırlama ve model denemelerinde çalışacak.","Kars"),
 ("P04","I05","SQL","Python","PostgreSQL","Derin öğrenme","Docker",
  "Hastane acil servis bekleme sürelerinin analizi",
  "Bir şehir hastanesinin anonim acil servis kayıtlarıyla bekleme sürelerini etkileyen etmenleri inceleyeceğiz. Öğrenci veri temizleme, sorgular ve görselleştirmede çalışacak.","Hakkari"),
 ("P05","I06","C","Mikrodenetleyici programlama","C++","FPGA","VHDL",
  "Akıllı ev için enerji tüketimi ölçen priz",
  "Ev aletlerinin anlık güç tüketimini ölçüp telefona gönderen bir akıllı priz prototipi geliştirilecek. Öğrenci gömülü yazılım ve devre denemelerinde çalışacak.","Trabzon"),
 ("P06","I07","ROS","C++","C","PLC programlama","Hidrolik sistemler",
  "Depo içinde raf sayımı yapan mobil robot",
  "Bir lojistik deposunda rafları dolaşıp ürün sayan tekerlekli bir robotun yazılımı geliştirilecek. Öğrenci yol planlama ve sensör entegrasyonunda çalışacak.","Diyarbakır"),
 ("P07","I08","SolidWorks","ANSYS","CATIA","CNC programlama","Termodinamik",
  "Tarım römorku şasisinin hafifletilmesi",
  "Bir tarım makineleri üreticisinin römork şasisini dayanımı koruyarak hafifletmek için tasarım ve analiz yapılacak. Öğrenci modelleme ve sonlu elemanlar analizinde çalışacak.","Samsun"),
 ("P08","I09","SAP2000","Deprem mühendisliği","Tekla Structures","Hidroloji","Ulaştırma planlaması",
  "Çelik endüstri yapılarında rüzgâr yükü değerlendirmesi",
  "Organize sanayi bölgesindeki çelik fabrika binalarının rüzgâr yüklerine göre davranışı incelenecek. Öğrenci yapısal modelleme ve rapor hazırlamada çalışacak.","Antalya"),
 ("P09","I10","Hücre kültürü","qPCR","RNA dizileme","Ekoloji saha çalışması","Bitki ıslahı",
  "Probiyotik bakterilerin bağırsak hücrelerine etkisi",
  "Seçilen probiyotik suşların bağırsak epitel hücre hatlarında iltihap belirteçlerine etkisi incelenecek. Öğrenci hücre deneyleri ve gen ifadesi ölçümlerinde çalışacak.","Edirne"),
 ("P10","I11","SPSS","Ölçek uygulama","Stata","Ameliyathane hemşireliği","Diyaliz",
  "Diyabetli hastalarda ilaç uyumunun izlenmesi",
  "Diyabet polikliniğine gelen hastalarda ilaç kullanım uyumu ölçeklerle izlenecek. Öğrenci veri toplama, ölçek uygulama ve analizde görev alacak.","Kars"),
 ("P11","I12","R","Linux","Julia","Hücre kültürü","Mikroskopi",
  "Toprak mikrobiyomunda tarım ilacı etkisinin dizi verisiyle incelenmesi",
  "Farklı ilaç uygulanan tarlalardan alınan toprak örneklerinin dizi verisiyle mikrobiyal çeşitlilik karşılaştırılacak. Öğrenci analiz akışını kuracak ve sonuçları raporlayacak.","İzmir"),
 ("P12","I13","Derinlemesine görüşme","Nitel araştırma","Etnografi","Yapısal eşitlik modellemesi","SPSS",
  "Kırdan kente göç eden gençlerin iş arama deneyimleri",
  "Son beş yılda kente göç etmiş gençlerle görüşülerek iş arama süreçleri ve ağları incelenecek. Öğrenci görüşmeleri yürütecek ve dökümleri kodlayacak.","Edirne"),
 ("P13","I14","PsychoPy","SPSS","E-Prime","Oyun terapisi","Aile danışmanlığı",
  "Uyku yoksunluğunun karar vermeye etkisi",
  "Bir gece uykusuz kalan katılımcıların risk alma kararları bilgisayarlı bir görevle ölçülecek. Öğrenci deney oturumlarını yürütecek ve verileri analiz edecek.","Van"),
 ("P14","I15","Stata","Ekonometri","SAS","Muhasebe","Pazarlama araştırması",
  "Kredi kartı faiz düzenlemesinin hane harcamalarına etkisi",
  "Hane bütçe anketleriyle kredi kartı faiz tavanı değişikliğinin harcamalara etkisi tahmin edilecek. Öğrenci veri hazırlama ve ekonometrik modellerde çalışacak.","Hakkari"),
 ("P15","I16","KVKK","Hukuki araştırma","GDPR","Ceza muhakemesi","Vergi hukuku",
  "Belediyelerde kamera kayıtlarının hukuka uygunluğu",
  "Belediyelerin kent kameralarıyla kişisel veri işlemesinin mevzuata ve kurul kararlarına uygunluğu incelenecek. Öğrenci mevzuat ve karar taraması yapacak.","Erzurum"),
 ("P16","I17","Haber yazımı",None,"Editörlük","Radyo programcılığı","Halkla ilişkiler",
  "Belediye ihalelerinin veriyle haberleştirilmesi",
  "Açık ihale kayıtlarından belediye harcamalarına dair haber dosyaları hazırlanacak. Öğrenci veri derleme, görselleştirme ve haber metinlerinde çalışacak.","Kayseri"),
 ("P17","I18","AutoCAD","Rölöve","ArchiCAD","Peyzaj tasarımı","Kentsel tasarım",
  "Tarihi bir köy camisinin belgelenmesi ve onarım önerisi",
  "Kırsaldaki ahşap bir köy camisinin ölçülü çizimleri hazırlanıp hasar tespiti yapılacak ve onarım önerisi geliştirilecek. Öğrenci saha ölçümü ve çizimlerde çalışacak.","Diyarbakır"),
 ("P18","I19","Materyal geliştirme",None,"Ölçme ve değerlendirme","Rehberlik","Okul öncesi eğitim",
  "İlkokulda okuma güçlüğü için dijital etkinlik seti",
  "Okuma güçlüğü çeken ilkokul öğrencileri için tablette kullanılacak kısa etkinlikler hazırlanacak ve sınıfta denenecek. Öğrenci materyal tasarımında çalışacak.","Trabzon"),
 ("P19","I20","Numune hazırlama","Su ve atık su arıtımı","Hava kirliliği kontrolü","Yenilenebilir enerji sistemleri","Akustik",
  "Zeytinyağı fabrikası karasularının arıtılabilirliği",
  "Zeytinyağı üretiminden çıkan karasuyun farklı arıtma yöntemleriyle arıtılabilirliği laboratuvarda denenecek. Öğrenci numune hazırlama ve analizlerde çalışacak.","Rize"),
 ("P20","I04","Flutter","Dart","React Native","Siber güvenlik","SAP",
  "Kampüs içi kayıp eşya bildirme uygulaması",
  "Öğrencilerin kampüste kaybettikleri ve buldukları eşyaları bildirebileceği bir mobil uygulama yazılacak. Öğrenci arayüz ve veri tabanı bağlantısını geliştirecek.","Erzurum"),
]

P = {p['id']: p for p in profiles}
# Kullanıcı isteği (17.12): yalnızca mühendislik (ve bilgisayar programcılığı) öğrencileri.
ENG = {"P01","P02","P03","P05","P06","P07","P08","P19","P20"}
# Küçük kontrol grubu (başka alanlar): ayarın yalnızca mühendislikte mi işe yaradığını görmek için.
KONTROL = {"P04","P09","P13","P14"}
B = [b for b in B if b[0] in ENG | KONTROL]

def replace_text(l, old, new):
    # Gereksinim değişince açıklama da aynı beceriyi anmalı; yoksa ilan kendi içinde çelişir
    # ve yargıç açıklamaya bakıp eksik beceriyi görmezden gelebilir. "C" gibi kısa adlar C++ / C# içinde değiştirilmez.
    pat = re.compile(r'(?<![\w+#])' + re.escape(old) + r'(?![\w+#])')
    l['title'] = pat.sub(new, l['title']); l['description'] = pat.sub(new, l['description'])

def replace_req(l, old, new, imp=None):
    replace_text(l, old, new)
    for r in l['requirements']:
        if r['skill'] == old:
            r['skill'] = new
            if imp: r['importance'] = imp
            return
    raise KeyError(f"{l['id']}: {old} yok")

# Düzeltme (17.12): ilk sürüm öğrencinin becerisini ilgisiz bir beceriyle değiştiriyordu; açıklama da değişince
# "Uygulama Siber güvenlik ile yazılacak" gibi anlamsız ilanlar çıktı. Artık eksik kopyalarında projeye uygun ama
# öğrencide olmayan Gerekli beceri EKLENİR ve açıklamaya bir cümleyle yazılır; yakın beceri kopyasında ad değiştirilir.
# profil: (yakın kopyada değişen beceri X, yerine gelen yakın beceri, eklenen eksik 1, eklenen eksik 2)
Y = {
 "P01": ("Python", "R", "Docker", "SQL"),
 "P02": ("React", "Angular", "TypeScript", "GraphQL"),
 "P03": ("Python", "R", "Docker", "PyTorch"),
 "P04": ("SQL", "PostgreSQL", "Power BI", "ArcGIS"),
 "P05": ("C", "C++", "FPGA", "Sinyal işleme"),
 "P06": ("C++", "C", "PLC programlama", "Derin öğrenme"),
 "P07": ("SolidWorks", "CATIA", "CNC programlama", "Python"),
 "P08": ("SAP2000", "Tekla Structures", "Geoteknik", "Fotogrametri"),
 "P09": ("qPCR", "Dijital PCR", "Akış sitometrisi", "Biyoistatistik"),
 "P13": ("PsychoPy", "E-Prime", "EEG", "Python"),
 "P14": ("Stata", "SAS", "Python", "Makine öğrenmesi"),
 "P19": ("Numune hazırlama", "Numune alma", "HPLC", "Mikrobiyoloji"),
 "P20": ("Flutter", "React Native", "Kotlin", "Node.js"),
}

def add_req(l, skill, imp="Required", sentence=True):
    assert all(r['skill'] != skill for r in l['requirements']), (l['title'], skill)
    l['requirements'].append({"skill": skill, "importance": imp})
    if not sentence: return
    l['description'] = l['description'].rstrip() + (f" Projede ayrıca {skill} bilgisi gerekecek." if imp == "Required" else f" {skill} bilen adaylar tercih edilir.")

out, meta = [], []
for (pid, lid, _X, _X2, _rel, _u1, _u2, alt_t, alt_d, far) in B:
    X, rel, a1, a2 = Y[pid]
    base = listings[lid]
    st = P[pid]
    assert X in st['skills'] and any(r['skill'] == X for r in base['requirements']), (pid, X)
    assert a1 not in st['skills'] and a2 not in st['skills'], (pid, a1, a2)
    variants = []
    variants.append(("aynisi", "temel ilan, değişiklik yok", copy.deepcopy(base)))
    v = copy.deepcopy(base); replace_req(v, X, rel)
    d = f"{X} → {rel} (yakın beceri, öğrencide yok)"
    if pid == "P20":   # React Native'in dili Dart değil; ilan kendi içinde tutarlı kalsın (JavaScript öğrencide var)
        replace_req(v, "Dart", "JavaScript"); d += "; Dart → JavaScript"
    variants.append(("yakin_beceri", d, v))
    v = copy.deepcopy(base); add_req(v, a1); variants.append(("eksik_1", f"+ Gerekli {a1} (öğrencide yok)", v))
    v = copy.deepcopy(base); add_req(v, a1, sentence=False); add_req(v, a2, sentence=False)
    v['description'] = v['description'].rstrip() + f" Projede ayrıca {a1} ve {a2} bilgisi gerekecek."
    variants.append(("eksik_2", f"+ Gerekli {a1}, {a2} (öğrencide yok)", v))
    v = copy.deepcopy(base); add_req(v, a1, "Preferred"); variants.append(("eksik_tercih", f"+ Tercih edilen {a1} (öğrencide yok)", v))
    v = copy.deepcopy(base); v['title'] = alt_t; v['description'] = alt_d; variants.append(("konu", "başka konu, aynı beceriler", v))
    v = copy.deepcopy(base); v['title'] = alt_t; v['description'] = alt_d; add_req(v, a1); variants.append(("konu_eksik", f"başka konu + Gerekli {a1}", v))
    v = copy.deepcopy(base); v['hoursPerWeek'] = st['hoursPerWeek'] + 14; variants.append(("saat", f"haftalık saat {base['hoursPerWeek']} → {v['hoursPerWeek']} (öğrenci {st['hoursPerWeek']})", v))
    v = copy.deepcopy(base); v['workMode'] = 'OnSite'; v['locations'] = [{"city": far, "district": ""}]; variants.append(("uzak", f"yerinde, {far} (öğrenci {st['city']}, taşınmaz)", v))
    v = copy.deepcopy(base); v['hoursPerWeek'] = st['hoursPerWeek'] + 5; variants.append(("saat_az", f"haftalık saat {base['hoursPerWeek']} → {v['hoursPerWeek']} (öğrenci {st['hoursPerWeek']})", v))
    extra = [k for k in st['skills'] if all(k != r['skill'] for r in base['requirements'])][:2]
    v = copy.deepcopy(base); v['requirements'] += [{"skill": k, "importance": "Preferred"} for k in extra]; variants.append(("tercih_ekstra", "Tercih edilen olarak eklendi: " + ", ".join(extra), v))
    for kind, desc, v in variants:
        meta.append((pid, kind, desc, v))

# Kodlar rastgele: etiketleyici hangi kopyanın temel ilan olduğunu koddan çıkaramasın.
codes = random.sample(range(100, 1000), len(meta))
pairs = []
for (pid, kind, desc, v), c in zip(meta, codes):
    v['id'] = f"Y{c}"
    out.append(v); pairs.append((pid, v['id'], kind, desc))
out.sort(key=lambda l: l['id'])

import os
os.makedirs('veri_yakin', exist_ok=True)
# Ek mühendislik öğrencileri (veri_genis, Gemini'nin yazdığı daha kısa profiller): kendi kopyaları yok,
# yalnızca mühendislik kopyalarıyla çapraz çiftlerde yer alırlar. Amaç profil sayısını artırmak.
EK = {"P23", "P25", "P27", "P32", "P37"}
genis = [p for p in json.load(open('veri_genis/profiller.json', encoding='utf-8')) if p['id'] in EK]
json.dump([p for p in profiles if p['id'] in ENG | KONTROL] + genis, open('veri_yakin/profiller.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
json.dump(out, open('veri_yakin/ilanlar.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
with open('veri_yakin/degisiklikler.csv', 'w', encoding='utf-8', newline='') as f:
    w = csv.writer(f); w.writerow(['kaynak_profil', 'ilan', 'tur', 'degisiklik']); [w.writerow(p) for p in sorted(pairs)]
print(len(out), "ilan,", len(pairs), "çift")

# Etiketlenecek çiftler: her profil kendi 11 kopyasıyla; ayrıca motorun başvurabilir bulduğu çapraz çiftler.
# Çapraz çiftler motor puanlaması (puanla --veri veri_yakin) sonrasında cift_sec ile eklenir.
