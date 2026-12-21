import sys,json,numpy as np,onnxruntime as ort
from tokenizers import Tokenizer
sys.stdout.reconfigure(encoding='utf-8')
import os; M=os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'modeller', 'turkish-e5') + '/'
cfg=json.load(open(M+'asisteer_model.json',encoding='utf-8'))
tok=Tokenizer.from_file(M+'tokenizer.json'); tok.enable_truncation(256)
s=ort.InferenceSession(M+'model.onnx',providers=['CPUExecutionProvider'])
names=[i.name for i in s.get_inputs()]
def emb(t,q=False):
    e=tok.encode((cfg['QueryPrefix'] if q else '')+t); ids=np.array([e.ids],dtype=np.int64); m=np.array([e.attention_mask],dtype=np.int64)
    feed={'input_ids':ids,'attention_mask':m}
    if 'token_type_ids' in names: feed['token_type_ids']=np.zeros_like(ids)
    h=s.run(None,feed)[0][0]; v=(h*m[0][:,None]).sum(0)/m.sum(); return v/np.linalg.norm(v)
