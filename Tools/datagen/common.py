import os
import json, os
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Arthalion", "Data")
def write(name, data):
    os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, name + ".json"), "w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=1)
    print("wrote", name, len(data) if hasattr(data, "__len__") else "")
def clean(d):
    """usuwa None z dictów"""
    if isinstance(d, dict): return {k: clean(v) for k, v in d.items() if v is not None}
    if isinstance(d, list): return [clean(x) for x in d]
    return d
