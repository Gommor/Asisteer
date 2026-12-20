"""oneri.json'u Berkay'ın onayı için Excel'e çevirir. Kullanım: python onay_excel.py onay.xlsx
Her satırın "Onay" sütunu E ile dolu gelir; reddedilenler H yapılır. Okuma: onaylananlar koda aktarılırken."""
import json, sys
from openpyxl import Workbook
from openpyxl.styles import Alignment, Font, PatternFill
from openpyxl.worksheet.datavalidation import DataValidation

o = json.load(open("oneri.json", encoding="utf-8"))
wb = Workbook(); ws = wb.active; ws.title = "Yönerge"
for i, t in enumerate([
    "Beceri kataloğu ve beceri ağacı genişletme önerisi (Claude alt ajanı, 17.12)",
    "Her sayfada \"Onay\" sütunu E ile dolu gelir. Yanlış ya da gereksiz bulduğun satırı H yap; istersen Not'a sebebini yaz.",
    "Önemli: \"Alt-üst bağları\" sayfası eşleşmeyi en çok etkileyen kısım. Alt bilen aday, üst isteğini tam karşılar;",
    "aynı üstün altındaki iki kardeş (ör. SolidWorks ve CATIA) birbirine yakın sayılır. \"Bunları bilen birbirinin işini yapabilir mi?\" diye bak.",
    "\"Kararlar\" sayfasındaki 4 soruyu ayrıca cevapla.",
    "Otomatik kontrol geçti: döngü yok, bağların iki ucu katalogda, virgül yok, eş anlam çakışması yok (biri hariç, Kararlar 3).",
], 1):
    ws.cell(row=i, column=1, value=t)
ws["A1"].font = Font(bold=True, size=13); ws.column_dimensions["A"].width = 130

def sheet(title, cols, rows):
    s = wb.create_sheet(title); s.append(["Onay", *cols, "Not"])
    for r in rows: s.append(["E", *r, None])
    for c in s[1]: c.font = Font(bold=True); c.fill = PatternFill("solid", fgColor="DDE7F3")
    dv = DataValidation(type="list", formula1='"E,H"'); s.add_data_validation(dv); dv.add(f"A2:A{max(2, s.max_row)}")
    s.column_dimensions["A"].width = 7
    for k, col in enumerate("BCDEFG"[:len(cols) + 1]):
        s.column_dimensions[col].width = 60 if (k < len(cols) and cols[k] in ("Beceriler", "Gerekçe", "Gruplar")) else 28
    for row in s.iter_rows(min_row=2):
        for c in row: c.alignment = Alignment(wrap_text=True, vertical="top")
    s.freeze_panes = "B2"

sheet("Bölümler", ["Bölüm", "Gruplar", "Gerekçe"], [(b["ad"], ", ".join(b["gruplar"]), b["gerekce"]) for b in o["bolumler"]])
sheet("Yeni gruplar", ["Anahtar", "Ad", "Alan", "Beceriler", "Gerekçe"],
      [(g["anahtar"], g["ad"], g["alan"], ", ".join(g["beceriler"]), g["gerekce"]) for g in o["yeni_gruplar"]])
sheet("Yeni beceriler", ["Grup", "Beceri", "Gerekçe"], [(b["grup"], b["ad"], b["gerekce"]) for b in sorted(o["yeni_beceriler"], key=lambda x: x["grup"])])
sheet("Bölüme grup ekleri", ["Bölüm", "Grup", "Gerekçe"], [(b["bolum"], b["grup"], b["gerekce"]) for b in o["bolum_grup_ekleri"]])
sheet("Ara kavramlar", ["Kavram", "Grup"], [(a["ad"], a["grup"]) for a in o["ara_kavramlar"]])
sheet("Alt-üst bağları", ["Alt (özel)", "Üst (genel)", "Gerekçe"], [(b["alt"], b["ust"], b["gerekce"]) for b in sorted(o["inceltmeler"], key=lambda x: x["ust"])])
sheet("Eş anlamlar", ["Yazım", "Katalogdaki beceri"], [(e["yazim"], e["beceri"]) for e in sorted(o["es_anlamlar"], key=lambda x: x["beceri"])])

k = wb.create_sheet("Kararlar"); k.append(["Soru", "Önerim", "Kararın"])
for q, a in [
    ("1. Robotik altında ROS, SLAM, Hareket planlama, Endüstriyel robot programlama; Geoteknik altında PLAXIS ve Kaya mekaniği birbirine yakın sayılacak. Kabul mü?",
     "Kabul (aynı alanın araçları; yakın sayılması makul)"),
    ("2. CFD 'Akışkanlar mekaniği' altına alınsın mı? Yalnızca ANSYS yazan aday 'Akışkanlar mekaniği' isteğini de tam karşılar hale gelir.",
     "Kabul (CFD akışkanlar mekaniğinin uygulamasıdır)"),
    ("3. 'ulaşım planlama' → 'Ulaştırma planlama' eş anlamı, planlama ve inşaat gruplarındaki iki beceriyi tek düğümde birleştirir.",
     "Kabul (aynı kavram, iki yazım)"),
    ("4. 'Kalite kontrol' → 'Kalite yönetimi' ve 'Sistematik derleme' → 'Literatür taraması' altına taşınsın mı?",
     "Kabul (anlamca doğru; kaybedilen yakınlık zaten eşik altındaydı)"),
]:
    k.append([q, a, None])
for c in k[1]: c.font = Font(bold=True)
k.column_dimensions["A"].width = 90; k.column_dimensions["B"].width = 45; k.column_dimensions["C"].width = 20
for row in k.iter_rows(min_row=2):
    for c in row: c.alignment = Alignment(wrap_text=True, vertical="top")
wb.save(sys.argv[1]); print("yazıldı", sys.argv[1])
