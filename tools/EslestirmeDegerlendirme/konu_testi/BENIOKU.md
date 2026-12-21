# Konu uyumu test kümesi (21.12.2026)

Konu uyumunun (F2) uyan konuyu yükseltip uymayanı düşük tutup tutmadığını ölçmek için kategorili ilan–profil çiftleri.

- `veri.py`: 15 ilan (14 yazılmış + yerel sitedeki gerçek "yanıltıcı başlık" deneme ilanı), 36 profil, 540 çift.
  Kategoriler: **aynı konu** (konu kelimeleri projede geçiyor), **zor aynı konu** (konu ürün adı ve teknoloji arkasında,
  Gemini'nin kısa özetleri gibi; kullanıcının gerçek DeepVerify projesi dahil), **yakın konu** (aynı alan, farklı alt konu), **ilgisiz**.
  Etiketleri Claude yazdı; yargıçlı kümelerin yerine değil, onlara ek olarak kullanılır.
- `olc.py`: motorun konu uyumunu Python'da birebir kopyalar (turkish-e5, ONNX; F2 = (kos − 0,30) / 0,25) ve seçenekleri karşılaştırır.
  Çalıştırma: `python olc.py` (onnxruntime, tokenizers, numpy gerekir; model `modeller/turkish-e5`).
- Sonuçlar: `../sonuc/d279_konu_uyumu.md`.
