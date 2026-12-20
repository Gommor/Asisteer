"""Hugging Face gömme modelini Asisteer'in okuduğu ONNX klasörüne çevirir.

Kullanım (Python 3.11, paketler: torch, transformers, sentencepiece, onnx):
    python onnx_cevir.py <indirilen_model_klasoru> <hedef_klasor> <asisteer_model.json>
Örnek:
    python onnx_cevir.py indir/turkish-e5 ../../modeller/turkish-e5 asisteer_model.turkish-e5.json

Çıktı: model.onnx + tek dosyada ağırlıklar (model.onnx_data), parçalayıcı dosyaları ve asisteer_model.json.
optimum 1.27, transformers 5 ile uyumsuz olduğu için doğrudan torch.onnx.export kullanılır (opset 17).
"""
import os
import shutil
import sys
import tempfile

import onnx
import torch
from transformers import AutoModel, AutoTokenizer

src, dst, ayar = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(dst, exist_ok=True)
model = AutoModel.from_pretrained(src).eval()
tok = AutoTokenizer.from_pretrained(src)
enc = tok(["Merhaba dünya", "Python ile veri analizi"], padding=True, return_tensors="pt")


class Wrap(torch.nn.Module):
    def __init__(self, m):
        super().__init__()
        self.m = m

    def forward(self, input_ids, attention_mask):
        return self.m(input_ids=input_ids, attention_mask=attention_mask).last_hidden_state


with tempfile.TemporaryDirectory() as tmp:
    ham = os.path.join(tmp, "model.onnx")
    torch.onnx.export(Wrap(model), (enc["input_ids"], enc["attention_mask"]), ham,
        input_names=["input_ids", "attention_mask"], output_names=["last_hidden_state"],
        dynamic_axes={"input_ids": {0: "b", 1: "t"}, "attention_mask": {0: "b", 1: "t"}, "last_hidden_state": {0: "b", 1: "t"}},
        opset_version=17, dynamo=False, external_data=True)
    # Dışa aktarım ağırlıkları çok sayıda dosyaya böler; tek model.onnx_data dosyasında toplanır.
    m = onnx.load(ham)
    onnx.save_model(m, os.path.join(dst, "model.onnx"), save_as_external_data=True,
                    all_tensors_to_one_file=True, location="model.onnx_data")

for f in ["sentencepiece.bpe.model", "tokenizer.json", "tokenizer_config.json", "special_tokens_map.json", "config.json"]:
    if os.path.exists(os.path.join(src, f)):
        shutil.copy(os.path.join(src, f), dst)
shutil.copy(ayar, os.path.join(dst, "asisteer_model.json"))
print("BITTI:", dst)
