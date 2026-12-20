import json, re, sys, unicodedata
root = sys.argv[1]
oneri = json.load(open(sys.argv[2], encoding="utf-8"))
cat = open(root + "/Data/Katalog/SkillCatalog.cs", encoding="utf-8").read()
tree = open(root + "/Data/Katalog/SkillTree.cs", encoding="utf-8").read()
catalog_cs = open(root + "/Data/Katalog/Catalog.cs", encoding="utf-8").read()
cv = open(root + "/Services/CvOkuma/CvExtractor.cs", encoding="utf-8").read()
sm = open(root + "/Services/Eslestirme/SkillMatch.cs", encoding="utf-8").read()

def key(s):
    s = s.lower().replace("i̇", "i")
    tr = str.maketrans("çğıöşüâîû", "cgiosuaiu")
    s = s.replace("İ".lower(), "i").translate(tr)
    s = "".join(c if c.isalnum() or c in "+#." else " " for c in s)
    return " ".join(t.strip(".") for t in s.split() if t.strip("."))

groups = {}
for m in re.finditer(r'new\("(\w+)", "([^"]+)",\s*\[(.*?)\]\)', cat, re.S):
    groups[m.group(1)] = re.findall(r'"([^"]+)"', m.group(3))
domains = set(re.findall(r'\] = "([^"]+)"', tree.split("ExactOnlyGroups")[0]))
concepts = dict(re.findall(r'\["([^"]+)"\] = "(\w+)"', tree.split("ConceptGroups { get; }")[-1] if False else tree.split("string> ConceptGroups")[1]))
refs = re.findall(r'\("([^"]+)", "([^"]+)"\)', tree.split("Refinements =")[1].split("ConceptGroups =")[0])
depts = re.findall(r'"([^"]+)"', catalog_cs.split("DepartmentNames =")[1].split("];")[0])
aliases = re.findall(r'\("([^"]+)", "([^"]+)"\)', cv.split("SkillAliases =")[1].split("];")[0])
aliases += re.findall(r'\("([^"]+)", "([^"]+)"\)', sm.split("ExtraAliases =")[1].split("];")[0])
print(f"mevcut: {len(groups)} grup, {len(refs)} bag, {len(concepts)} kavram, {len(depts)} bolum, {len(aliases)} es anlam")

errs = []
for g in oneri["yeni_gruplar"]:
    if g["anahtar"] in groups: errs.append("grup var: " + g["anahtar"])
    if g["alan"] not in domains: errs.append("alan yok: " + g["alan"])
    groups[g["anahtar"]] = list(g["beceriler"])
for b in oneri["yeni_beceriler"]:
    if b["grup"] not in groups: errs.append("grup yok: " + b["grup"])
    elif b["ad"] in groups[b["grup"]]: errs.append("zaten grupta: " + b["ad"])
    else: groups[b["grup"]].append(b["ad"])
for c in oneri["ara_kavramlar"]:
    if c["grup"] not in groups: errs.append("kavram grubu yok: " + c["grup"])
    concepts[c["ad"]] = c["grup"]
allskills = {s for v in groups.values() for s in v}
for s in allskills:
    if "," in s: errs.append("virgul: " + s)
nodes = {key(s) for s in allskills} | {key(c) for c in concepts}
for c in oneri["ara_kavramlar"]:
    if key(c["ad"]) in {key(s) for s in allskills}: errs.append("kavram katalogda da var: " + c["ad"])
for d in oneri["bolumler"]:
    if d["ad"] in depts: errs.append("bolum var: " + d["ad"])
    for g in d["gruplar"]:
        if g not in groups: errs.append(f"bolum grubu yok: {g} ({d['ad']})")
for e in oneri["bolum_grup_ekleri"]:
    if e["bolum"] not in depts: errs.append("bolum yok: " + e["bolum"])
    if e["grup"] not in groups: errs.append("ek grup yok: " + e["grup"])
existing = {(key(a), key(b)) for a, b in refs}
allrefs = list(existing)
for r in oneri["inceltmeler"]:
    a, b = key(r["alt"]), key(r["ust"])
    if a not in nodes: errs.append("alt tanimsiz: " + r["alt"])
    if b not in nodes: errs.append("ust tanimsiz: " + r["ust"])
    if (a, b) in existing: errs.append("bag zaten var: " + r["alt"])
    allrefs.append((a, b))
par = {}
for a, b in allrefs: par.setdefault(a, set()).add(b)
def cyc(n, seen):
    if n in seen: return True
    return any(cyc(p, seen | {n}) for p in par.get(n, ()))
for n in par:
    if cyc(n, frozenset()): errs.append("dongu: " + n)
known_alias = {key(a): key(s) for a, s in aliases}
for e in oneri["es_anlamlar"]:
    k = key(e["yazim"])
    if k in known_alias: errs.append("es anlam zaten var: " + e["yazim"])
    if key(e["beceri"]) not in nodes: errs.append("es anlam hedefi yok: " + e["beceri"])
    if k in nodes and k != key(e["beceri"]): errs.append("es anlam baska bir beceriyi yutar: " + e["yazim"])
# mevcut es anlamlarin hedefi agacta mi
for a, s in aliases:
    if key(s) not in nodes: print("UYARI mevcut es anlam agacta degil:", a, "->", s)
print("\n".join(errs) if errs else "HATA YOK")
print("sayilar:", {k: len(v) for k, v in oneri.items()})
