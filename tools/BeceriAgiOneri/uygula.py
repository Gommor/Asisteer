"""Onaylanan beceri ağı önerisini (oneri.json) C# kataloglarına ekler (17.12).
Kararlar (Berkay "ayrıntıya sen karar ver" dedi; kritik olanlar sohbette soruldu):
  - Reddedilen bağ: Kaya mekaniği → Geoteknik (madencilikte ayrı dal; PLAXIS ile yakın sayılmamalı).
  - Reddedilen eş anlam: "ulaşım planlama" → Ulaştırma planlama (iki ayrı katalog becerisini birleştiriyordu).
  - Eklenen bağ: Fotogrametri → Uzaktan algılama (Rölöve bağı yüzünden harita grubundan kopuktu).
Kullanım: python uygula.py <Asisteer proje klasörü>"""
import json, re, sys, unicodedata
root = sys.argv[1]
o = json.load(open("oneri.json", encoding="utf-8"))
REJECT_LINKS = {("Kaya mekaniği", "Geoteknik")}
REJECT_ALIASES = {"ulaşım planlama"}
EXTRA_LINKS = [("Fotogrametri", "Uzaktan algılama", "harita yolu")]

def q(s): return '"' + s.replace('"', '\\"') + '"'
def rd(p): return open(f"{root}/{p}", encoding="utf-8").read()
def wr(p, s): open(f"{root}/{p}", "w", encoding="utf-8").write(s)
def fold(s):
    s = s.replace("ı", "i").replace("İ", "i").lower()
    s = "".join(c for c in unicodedata.normalize("NFKD", s) if not unicodedata.combining(c))
    return re.sub(r"[^a-z0-9]+", " ", s).strip()

# Catalog.cs: bölümler listenin sonuna (kimlikler sırayla gelir) + İngilizce adlar
p = "Data/Katalog/Catalog.cs"; s = rd(p)
anchor = '"Müzik", "Güzel Sanatlar", "Spor Bilimleri", "Turizm İşletmeciliği",\n'
assert anchor in s
names = [b["ad"] for b in o["bolumler"]]
s = s.replace(anchor, anchor + "        // Beceri ağı genişletmesi (17.12): yeni bölümler yalnızca sona eklenir, kimlikler sıradan gelir.\n"
              + "".join(f"        {q(n)},\n" for n in names))
EN = {"Elektrik Mühendisliği": "electrical engineering", "Elektronik ve Haberleşme Mühendisliği": "electronics and communication engineering",
      "Kontrol ve Otomasyon Mühendisliği": "control and automation engineering", "Enerji Sistemleri Mühendisliği": "energy systems engineering",
      "Metalurji ve Malzeme Mühendisliği": "metallurgical and materials engineering", "Maden Mühendisliği": "mining engineering",
      "Petrol ve Doğal Gaz Mühendisliği": "petroleum and natural gas engineering", "Jeofizik Mühendisliği": "geophysical engineering",
      "Fizik Mühendisliği": "engineering physics", "Biyomühendislik": "bioengineering", "Tekstil Mühendisliği": "textile engineering",
      "Otomotiv Mühendisliği": "automotive engineering", "Gemi İnşaatı ve Gemi Makineleri Mühendisliği": "naval architecture and marine engineering",
      "İmalat Mühendisliği": "manufacturing engineering", "Biyosistem Mühendisliği": "biosystems engineering"}
a2 = '        ("business administration", "isletme"),\n'
assert a2 in s
s = s.replace(a2, a2 + "".join(f"        ({q(e)}, {q(fold(t))}),\n" for t, e in EN.items() if t in names))
wr(p, s)

# SkillCatalog.cs: mevcut gruplara beceri, yeni gruplar, bölüm eşlemesi
p = "Data/Katalog/SkillCatalog.cs"; s = rd(p)
add = {}
for b in o["yeni_beceriler"]: add.setdefault(b["grup"], []).append(b["ad"])
for key, skills in add.items():
    m = re.search(r'new\("' + re.escape(key) + r'", "[^"]*",\s*\[(.*?)\]\)', s, re.S)
    assert m, key
    s = s[:m.end(1)] + ", " + ", ".join(q(x) for x in skills) + s[m.end(1):]
groups = "".join(f'        new({q(g["anahtar"])}, {q(g["ad"])},\n            [{", ".join(q(x) for x in g["beceriler"])}]),\n' for g in o["yeni_gruplar"])
m = re.search(r'(        new\("tourism".*?\]\),\n)(    \];)', s, re.S); assert m
s = s[:m.end(1)] + "        // Beceri ağı genişletmesi (17.12)\n" + groups + s[m.end(1):]
for e in o["bolum_grup_ekleri"]:
    m = re.search(r'\[' + re.escape(q(e["bolum"])) + r'\] = \[(.*?)\]', s); assert m, e
    s = s[:m.end(1)] + ", " + q(e["grup"]) + s[m.end(1):]
anchor = '        ["Turizm İşletmeciliği"] = ["tourism", "business"],\n'; assert anchor in s
s = s.replace(anchor, anchor + "".join(f'        [{q(b["ad"])}] = [{", ".join(q(g) for g in b["gruplar"])}],\n' for b in o["bolumler"]))
wr(p, s)

# SkillTree.cs: sürüm, grup alanları, bağlar, ara kavramlar
p = "Data/Katalog/SkillTree.cs"; s = rd(p)
assert 'public const string Version = "1";' in s
s = s.replace('public const string Version = "1";', 'public const string Version = "2"; // 2: genişletme (17.12)')
anchor = '["tourism"] = "Sanat ve spor",\n'; assert anchor in s
s = s.replace(anchor, anchor + "        " + ", ".join(f'[{q(g["anahtar"])}] = {q(g["alan"])}' for g in o["yeni_gruplar"]) + ",\n")
links = [(r["alt"], r["ust"]) for r in o["inceltmeler"] if (r["alt"], r["ust"]) not in REJECT_LINKS] + [(a, b) for a, b, _ in EXTRA_LINKS]
lines, cur = [], []
for a, b in links:
    cur.append(f"({q(a)}, {q(b)})")
    if len(cur) == 3: lines.append(", ".join(cur) + ","); cur = []
if cur: lines.append(", ".join(cur) + ",")
anchor = '("Canva", "Eğitim teknolojileri"),\n'; assert anchor in s
s = s.replace(anchor, anchor + "        // Genişletme (17.12, tools/BeceriAgiOneri)\n" + "".join("        " + l + "\n" for l in lines))
anchor = '["Nitel araştırma"] = "social_methods", ["Nicel araştırma"] = "social_methods",\n'; assert anchor in s
s = s.replace(anchor, anchor + "        " + ", ".join(f'[{q(c["ad"])}] = {q(c["grup"])}' for c in o["ara_kavramlar"]) + ",\n")
wr(p, s)

# SkillMatch.cs: eş anlamlar (yalnızca eşleştirmede; CV okumaya girmez)
p = "Services/Eslestirme/SkillMatch.cs"; s = rd(p)
anchor = '("sql server", "Microsoft SQL Server"),\n'; assert anchor in s
al = [e for e in o["es_anlamlar"] if e["yazim"] not in REJECT_ALIASES]
body = "".join(f"        ({q(e['yazim'])}, {q(e['beceri'])}),\n" for e in al)
s = s.replace(anchor, anchor + "        // Beceri ağı genişletmesi (17.12)\n" + body)
wr(p, s)
print("bölüm", len(names), "grup", len(o["yeni_gruplar"]), "beceri", sum(map(len, add.values())), "bağ", len(links), "eş anlam", len(al))
