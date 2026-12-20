"""Etiketleme Excel'ini üretir: Yönerge, Profiller, İlanlar ve 400 satırlık Puanlar sayfası.

Kullanım:  python etiketleme_excel.py <cikti.xlsx> [--veri <klasör>] [--ciftler <csv>]
--veri: test kümesi klasörü (varsayılan veri). --ciftler: yalnızca bu (profil,ilan) çiftleri; yoksa her profil × her ilan.
Gereken paket: openpyxl.
Her profil için ilan sırası sabit bir tohumla karıştırılır (etiketleyici sıradan etkilenmesin diye);
üç etiketleyici aynı dosyanın kopyasını kullanır.
"""
import json, random, sys, pathlib
from openpyxl import Workbook
from openpyxl.styles import Alignment, Font, PatternFill, Border, Side
from openpyxl.worksheet.datavalidation import DataValidation

HERE = pathlib.Path(__file__).parent
def opt(name):
    return sys.argv[sys.argv.index(name) + 1] if name in sys.argv else None


DATA = HERE / (opt("--veri") or "veri")
profiles = json.loads((DATA / "profiller.json").read_text(encoding="utf-8"))
listings = json.loads((DATA / "ilanlar.json").read_text(encoding="utf-8"))
PAIRS = None
if opt("--ciftler"):
    import csv
    PAIRS = {}
    for r in csv.DictReader(open(HERE / opt("--ciftler"), encoding="utf-8")):
        PAIRS.setdefault(r["profil"], set()).add(r["ilan"])
    profiles = [p for p in profiles if p["id"] in PAIRS]
    used = set().union(*PAIRS.values())
    listings = [l for l in listings if l["id"] in used]

STAGE = {"Associate": "Ön lisans", "Undergraduate": "Lisans", "Masters": "Yüksek lisans", "PhD": "Doktora"}
STATUS = {"Student": "öğrencisi", "Graduate": "mezunu"}
MODE = {"Remote": "Uzaktan", "Hybrid": "Hibrit", "OnSite": "Yerinde"}
IMP = {"Required": "Gerekli", "Preferred": "Tercih edilen"}
EDU = {"Associate": "Ön lisans", "Bachelor": "Lisans", "Master": "Yüksek lisans", "PhD": "Doktora", "Other": "Diğer"}


def level_text(key):
    s, st = key.split(":")
    return f"{STAGE[s]} {STATUS[st]}"


def period(e):
    a = f"{e.get('startMonth', '')}/{e['startYear']}" if e.get("startMonth") else str(e.get("startYear", ""))
    if e.get("current"):
        b = "halen"
    elif e.get("endYear"):
        b = f"{e.get('endMonth', '')}/{e['endYear']}" if e.get("endMonth") else str(e["endYear"])
    else:
        b = ""
    return f"{a} – {b}"


def profile_text(p):
    lines = [
        f"{p['fullName']} — {STAGE[p['stage']]} {STATUS[p['status']]}, {p['department']} ({p['university']})",
        f"Şehir: {p['city']}{' (taşınmaya açık)' if p['canRelocate'] else ''} · Haftada {p['hoursPerWeek']} saat · "
        f"Çalışma şekli: {', '.join(MODE[m] for m in p['acceptedModes'])}",
        f"Beceriler: {', '.join(p['skills'])}",
        f"Diller: {', '.join(l['name'] + ' ' + l['level'] for l in p['languages'])}",
        f"Hedef: {p['goal']}",
    ]
    if p.get("bio"):
        lines.append(f"Tanıtım: {p['bio']}")
    for e in p["education"]:
        t = f"Eğitim: {EDU[e['level']]}, {e['field']}, {e['institution']} ({e.get('startYear', '')} – {'devam' if e.get('ongoing') else e.get('endYear', '')})"
        if e.get("thesis"):
            t += f"; tez: {e['thesis']}"
        lines.append(t)
    for e in p["experience"]:
        lines.append(f"Deneyim: {e['title']}, {e['organization']} ({period(e)}): {e.get('summary', '')}")
    for pr in p["projects"]:
        lines.append(f"Proje: {pr['title']} ({pr.get('year', '')}): {pr['summary']}")
    for c in p["certifications"]:
        lines.append(f"Sertifika: {c['name']}, {c['issuer']} ({c.get('year', '')})")
    return "\n".join(lines)


def listing_text(l):
    locs = ", ".join(x["city"] + (f" ({x['district']})" if x.get("district") else "") for x in l["locations"])
    return "\n".join([
        l["title"],
        f"Çalışma şekli: {MODE[l['workMode']]}{' · Konum: ' + locs if locs else ''} · Haftada {l['hoursPerWeek']} saat · {l['durationWeeks']} hafta",
        f"Aday düzeyi: {', '.join(level_text(k) for k in l['candidateLevels'])}",
        f"Bölümler: {', '.join(l['departments']) if l['departments'] else 'Tüm bölümler'}",
        "Gereksinimler: " + "; ".join(f"{r['skill']} ({IMP[r['importance']]})" for r in l["requirements"]),
        f"Açıklama: {l['description']}",
    ])


def main():
    """Excel'i yazar. denetim_excel.py metin fonksiyonlarını kullanmak için bu dosyayı içe aktarır."""
    wrap = Alignment(wrap_text=True, vertical="top")
    bold = Font(bold=True)
    head_fill = PatternFill("solid", fgColor="DDE7F3")
    thin = Side(style="thin", color="BBBBBB")

    wb = Workbook()
    ws = wb.active
    ws.title = "Yönerge"
    guide = [
        "Asisteer eşleştirme değerlendirmesi — etiketleme yönergesi",
        "",
        "Her satırda bir öğrenci profili ve bir proje ilanı var. Kendinizi ilanı açan akademisyen ya da öğrenciye danışmanlık yapan biri yerine koyun:",
        "“Bu öğrenciye bu ilana başvurmasını ne kadar önerirdim?”",
        "",
        "Puanlar (yalnızca tam sayı):",
        "0 = Uygun değil. Başvurmasını önermem (alan çok farklı, gerekli becerilerin çoğu yok ya da başvuramaz).",
        "1 = Zayıf. Bazı şeyler tutuyor ama önemli eksikler var.",
        "2 = Uygun. Gerekli şeylerin çoğu var; birkaç eksikle başvurabilir.",
        "3 = Çok uygun. Tam bu öğrenci için.",
        "",
        "Başvuru koşulları: İlanın aday düzeyi, bölüm, çalışma şekli ya da şehri öğrenciye uymuyorsa öğrenci başvuramaz; bu durumda 0 verin.",
        "Yerinde ve hibrit ilanlarda öğrencinin şehri ilanın şehirlerinden birine günlük gidip gelinebilecek yakınlıkta olmalı (ör. İstanbul–Kocaeli olur, İstanbul–Ankara olmaz) ya da öğrenci taşınmaya açık olmalı.",
        "Profilin tamamına bakın: beceri listesine yazılmamış ama deneyim, proje ya da tezde anlatılan bir beceri de sayılır.",
        "Haftalık saat ve konu ilgisi de kararınızı etkileyebilir.",
        "",
        "Nasıl çalışılır: “Puanlar” sayfasında satırlar profile göre gruplanmıştır. Profil ve ilanın tamamı “Profiller” ve “İlanlar” sayfalarında.",
        "Lütfen başkalarıyla konuşmadan, kendi kararınızı verin. İstediğiniz kadar oturuma bölebilirsiniz. Not sütunu isteğe bağlıdır.",
        "Profiller ve ilanlar tamamen uydurmadır; gerçek kişilerle ilgisi yoktur.",
    ]
    for i, t in enumerate(guide, 1):
        c = ws.cell(row=i, column=1, value=t)
        c.alignment = Alignment(wrap_text=True)
    ws["A1"].font = Font(bold=True, size=14)
    ws.column_dimensions["A"].width = 130

    ws = wb.create_sheet("Profiller")
    ws.append(["Kod", "Profil"])
    for p in profiles:
        ws.append([p["id"], profile_text(p)])
    ws.column_dimensions["A"].width = 7
    ws.column_dimensions["B"].width = 140
    for row in ws.iter_rows(min_row=2):
        for c in row:
            c.alignment = wrap

    ws = wb.create_sheet("İlanlar")
    ws.append(["Kod", "İlan"])
    for l in listings:
        ws.append([l["id"], listing_text(l)])
    ws.column_dimensions["A"].width = 7
    ws.column_dimensions["B"].width = 140
    for row in ws.iter_rows(min_row=2):
        for c in row:
            c.alignment = wrap

    ws = wb.create_sheet("Puanlar")
    ws.append(["Profil", "İlan", "Profil özeti", "İlan özeti", "Puan (0-3)", "Not"])
    rng = random.Random(2026)
    for p in profiles:
        order = [l for l in listings if PAIRS is None or l["id"] in PAIRS[p["id"]]]
        rng.shuffle(order)
        short_p = f"{p['fullName']}: {STAGE[p['stage']]} {STATUS[p['status']]}, {p['department']}, {p['city']}, {p['hoursPerWeek']} sa/hf\n{', '.join(p['skills'])}"
        for l in order:
            locs = ", ".join(x["city"] for x in l["locations"]) or "—"
            short_l = f"{l['title']}\n{MODE[l['workMode']]} · {locs} · {l['hoursPerWeek']} sa/hf · " + \
                      ", ".join(r["skill"] + ("*" if r["importance"] == "Required" else "") for r in l["requirements"])
            ws.append([p["id"], l["id"], short_p, short_l, None, None])
    dv = DataValidation(type="whole", operator="between", formula1="0", formula2="3", allow_blank=True,
                        showErrorMessage=True, errorTitle="Geçersiz puan", error="0, 1, 2 ya da 3 girin.")
    ws.add_data_validation(dv)
    dv.add(f"E2:E{ws.max_row}")
    for w, col in zip([8, 7, 55, 75, 11, 30], "ABCDEF"):
        ws.column_dimensions[col].width = w
    for c in ws[1]:
        c.font = bold
        c.fill = head_fill
    for row in ws.iter_rows(min_row=2):
        for c in row:
            c.alignment = wrap
            c.border = Border(bottom=thin)
        row[4].fill = PatternFill("solid", fgColor="FFF6D6")
    ws.freeze_panes = "C2"
    ws.cell(row=1, column=8, value="* = Gerekli gereksinim").font = Font(italic=True)

    wb.save(sys.argv[1])
    print("yazıldı", sys.argv[1], "satır:", ws.max_row - 1)


if __name__ == "__main__":
    main()
