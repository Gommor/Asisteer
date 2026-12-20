"""Yapay zekâ yargıcının etiketlerini bir kişinin denetlemesi için Excel (kullanıcı kararı 17.12).

Kullanım:  python denetim_excel.py <cikti.xlsx> [--kor 16]
İki sayfa:
  1-Kör:     ilk N çift (varsayılan 16) YZ puanı GÖSTERİLMEDEN puanlanır. Amaç: YZ puanını görmenin kararı
             ne kadar etkilediğini (çapa etkisi) ölçmek; tezde "kör uyum" olarak raporlanır.
  2-Denetim: kalan çiftlerde YZ puanı ve gerekçesi görünür; "Katılıyorum" (E/H) ve gerekiyorsa "Olması gereken puan".
Çiftler veri_yakin/insan_ciftler.csv, YZ puanları sonuc/claude_yakin_ham.jsonl. Okuma: denetim_topla.py.
"""
import csv, json, random, sys, pathlib
from openpyxl import Workbook
from openpyxl.styles import Alignment, Font, PatternFill, Border, Side
from openpyxl.worksheet.datavalidation import DataValidation

import etiketleme_excel as ex  # profil/ilan metin biçimi aynı kalsın

HERE = pathlib.Path(__file__).parent
n_blind = int(sys.argv[sys.argv.index("--kor") + 1]) if "--kor" in sys.argv else 16
pairs = [(r["profil"], r["ilan"]) for r in csv.DictReader(open(HERE / "veri_yakin/insan_ciftler.csv", encoding="utf-8"))]
ai = {}
for line in open(HERE / "sonuc/claude_yakin_ham.jsonl", encoding="utf-8"):
    o = json.loads(line)
    for s in o["puanlar"]:
        ai[(o["profil"], s["ilan"])] = (s["puan"], s["gerekce"])
P = {p["id"]: p for p in json.loads((HERE / "veri_yakin/profiller.json").read_text(encoding="utf-8"))}
L = {l["id"]: l for l in json.loads((HERE / "veri_yakin/ilanlar.json").read_text(encoding="utf-8"))}

rng = random.Random(1712)
rng.shuffle(pairs)
blind, review = pairs[:n_blind], pairs[n_blind:]

wrap = Alignment(wrap_text=True, vertical="top")
bold = Font(bold=True)
head = PatternFill("solid", fgColor="DDE7F3")
fill = PatternFill("solid", fgColor="FFF6D6")
thin = Side(style="thin", color="BBBBBB")

wb = Workbook()
ws = wb.active
ws.title = "Yönerge"
for i, t in enumerate([
    "Asisteer — yapay zekâ puanlarının denetimi",
    "",
    "Soru her satırda aynı: “Bu öğrenciye bu ilana başvurmasını ne kadar önerirdim?”",
    "0 = Uygun değil · 1 = Zayıf (önemli eksikler var) · 2 = Uygun (birkaç eksikle başvurabilir) · 3 = Çok uygun",
    "Başvuru koşulu (düzey, bölüm, çalışma şekli, şehir) uymuyorsa 0. Beceri listesinde yazmayan ama proje/deneyimde anlatılan beceri de sayılır.",
    "",
    "1) Önce “1-Kör” sayfası: yapay zekânın puanını görmeden kendi puanınızı verin (yaklaşık 15 dakika).",
    "2) Sonra “2-Denetim” sayfası: yapay zekânın puanı ve gerekçesi yazıyor. Katılıyorsanız E; katılmıyorsanız H yazıp olması gereken puanı girin.",
    "Kör sayfayı bitirmeden denetim sayfasına bakmayın; ölçüm buna dayanıyor.",
    "Profillerin ve ilanların tamamı “Profiller” ve “İlanlar” sayfalarında. Hepsi uydurmadır.",
], 1):
    ws.cell(row=i, column=1, value=t).alignment = Alignment(wrap_text=True)
ws["A1"].font = Font(bold=True, size=14)
ws.column_dimensions["A"].width = 130

for title, ids, text in [("Profiller", sorted({p for p, _ in pairs}), lambda i: ex.profile_text(P[i])),
                         ("İlanlar", sorted({l for _, l in pairs}), lambda i: ex.listing_text(L[i]))]:
    s = wb.create_sheet(title)
    s.append(["Kod", title[:-3]])
    for i in ids:
        s.append([i, text(i)])
    s.column_dimensions["A"].width = 7
    s.column_dimensions["B"].width = 140
    for row in s.iter_rows(min_row=2):
        for c in row:
            c.alignment = wrap


def short(p, l):
    p, l = P[p], L[l]
    sp = f"{p['fullName']}: {ex.STAGE[p['stage']]} {ex.STATUS[p['status']]}, {p['department']}, {p['city']}, {p['hoursPerWeek']} sa/hf\n{', '.join(p['skills'])}"
    locs = ", ".join(x["city"] for x in l["locations"]) or "—"
    sl = f"{l['title']}\n{ex.MODE[l['workMode']]} · {locs} · {l['hoursPerWeek']} sa/hf · " + \
         ", ".join(r["skill"] + ("*" if r["importance"] == "Required" else "") for r in l["requirements"])
    return sp, sl


def style(s, widths, edit_cols):
    for w, col in zip(widths, "ABCDEFGHI"):
        s.column_dimensions[col].width = w
    for c in s[1]:
        c.font = bold
        c.fill = head
    for row in s.iter_rows(min_row=2):
        for c in row:
            c.alignment = wrap
            c.border = Border(bottom=thin)
        for k in edit_cols:
            row[k].fill = fill
    s.freeze_panes = "C2"


score_dv = lambda: DataValidation(type="whole", operator="between", formula1="0", formula2="3", allow_blank=True,
                                  showErrorMessage=True, errorTitle="Geçersiz puan", error="0, 1, 2 ya da 3 girin.")

s = wb.create_sheet("1-Kör")
s.append(["Profil", "İlan", "Profil özeti", "İlan özeti", "Puanınız (0-3)", "Not"])
for p, l in blind:
    s.append([p, l, *short(p, l), None, None])
dv = score_dv(); s.add_data_validation(dv); dv.add(f"E2:E{s.max_row}")
style(s, [8, 7, 55, 75, 12, 30], [4])

s = wb.create_sheet("2-Denetim")
s.append(["Profil", "İlan", "Profil özeti", "İlan özeti", "YZ puanı", "YZ gerekçesi", "Katılıyorum (E/H)", "Olması gereken (0-3)", "Not"])
for p, l in review:
    sc, why = ai[(p, l)]
    s.append([p, l, *short(p, l), sc, why, None, None, None])
dv = score_dv(); s.add_data_validation(dv); dv.add(f"H2:H{s.max_row}")
yn = DataValidation(type="list", formula1='"E,H"', allow_blank=True)
s.add_data_validation(yn); yn.add(f"G2:G{s.max_row}")
style(s, [8, 7, 45, 60, 8, 40, 11, 12, 25], [6, 7])

wb.save(sys.argv[1])
print("yazıldı", sys.argv[1], "kör:", len(blind), "denetim:", len(review))
