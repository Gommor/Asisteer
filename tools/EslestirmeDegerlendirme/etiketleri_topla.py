"""Etiketleyicilerin doldurduğu Excel dosyalarını (etiketleme_excel.py çıktısı) tek CSV'de toplar.

Kullanım:  python etiketleri_topla.py <cikti.csv> <e1.xlsx> <e2.xlsx> [<e3.xlsx> ...] [--yz <yz.xlsx|yz.csv>]

Her Excel'in "Puanlar" sayfasından Profil, İlan ve "Puan (0-3)" sütunları okunur. Çıktı: profil,ilan,e1,e2,e3[,yz]
(Labels.cs bunu okur). Boş ya da 0-3 dışı hücre eksik etikettir; uyarı verilir. Sıra her dosyada farklı olabilir,
eşleştirme profil+ilan kimliğiyle yapılır. Yapay zekâ yargıcı (--yz) yalnızca karşılaştırma içindir; insan
ortalamasına girmez. YZ dosyası CSV ise profil,ilan,puan sütunları beklenir.
"""
import csv
import sys

from openpyxl import load_workbook


def read_excel(path):
    ws = load_workbook(path, data_only=True, read_only=True)["Puanlar"]
    rows = ws.iter_rows(values_only=True)
    header = [str(h or "").strip() for h in next(rows)]
    ip, il = header.index("Profil"), header.index("İlan")
    ix = next(i for i, h in enumerate(header) if h.startswith("Puan"))
    out, bad = {}, 0
    for r in rows:
        if not r or r[ip] is None:
            continue
        key = (str(r[ip]).strip(), str(r[il]).strip())
        v = r[ix]
        try:
            v = float(v) if v not in (None, "") else None
        except (TypeError, ValueError):
            v = None
        if v is not None and not (0 <= v <= 3):
            v = None
        if v is None:
            bad += 1
        out[key] = v
    return out, bad


def read_judge(path):
    if path.lower().endswith(".xlsx"):
        return read_excel(path)[0]
    with open(path, encoding="utf-8-sig", newline="") as f:
        return {(r["profil"], r["ilan"]): (float(r["puan"]) if r.get("puan") not in (None, "") else None)
                for r in csv.DictReader(f)}


def main(argv):
    if "--yz" in argv:
        i = argv.index("--yz")
        judge_path = argv[i + 1]
        argv = argv[:i] + argv[i + 2:]
    else:
        judge_path = None
    if len(argv) < 3:
        sys.exit(__doc__)
    out_path, files = argv[1], argv[2:]

    raters = []
    for n, path in enumerate(files, 1):
        labels, missing = read_excel(path)
        print(f"e{n}: {path} — {len(labels)} satır, {missing} boş/geçersiz")
        raters.append(labels)
    judge = read_judge(judge_path) if judge_path else None

    keys = sorted(set().union(*[set(r) for r in raters]))
    for n, r in enumerate(raters, 1):
        absent = len(set(keys) - set(r))
        if absent:
            print(f"uyarı: e{n} dosyasında {absent} çift yok (farklı sürüm Excel mi?)")

    def fmt(v):
        return "" if v is None else (str(int(v)) if float(v).is_integer() else f"{v:g}")

    with open(out_path, "w", encoding="utf-8", newline="") as f:
        w = csv.writer(f)
        w.writerow(["profil", "ilan"] + [f"e{i}" for i in range(1, len(raters) + 1)] + (["yz"] if judge else []))
        for k in keys:
            w.writerow(list(k) + [fmt(r.get(k)) for r in raters] + ([fmt(judge.get(k))] if judge else []))
    full = sum(all(r.get(k) is not None for r in raters) for k in keys)
    print(f"yazıldı {out_path}: {len(keys)} çift, {full} tanesinde bütün etiketler dolu")


if __name__ == "__main__":
    main(sys.argv)
