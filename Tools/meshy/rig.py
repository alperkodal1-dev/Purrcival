"""Meshy otomatik iskelet: Builds/meshy/{Ad}.glb → Builds/meshy/mrig/{Ad}.fbx (5 kredi/karakter). MESHY_API_KEY ortamdan."""
import base64, json, os, sys, time, urllib.request
K = os.environ["MESHY_API_KEY"]; API = "https://api.meshy.ai/openapi/v1/rigging"
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
def req(m, u, b=None):
    r = urllib.request.Request(u, data=json.dumps(b).encode() if b else None, method=m, headers={"Authorization": "Bearer " + K, "Content-Type": "application/json"})
    with urllib.request.urlopen(r) as f: return json.load(f)
for n in sys.argv[1:]:
    try:
        glb = open(os.path.join(ROOT, "Builds", "meshy", n + ".glb"), "rb").read()
        h = 1.2 if n.startswith("Villager_Kid") else 1.6
        tid = req("POST", API, {"model_url": "data:application/octet-stream;base64," + base64.b64encode(glb).decode(), "height_meters": h})["result"]
        while True:
            r = req("GET", f"{API}/{tid}")
            if r["status"] in ("SUCCEEDED", "FAILED", "CANCELED", "EXPIRED"): break
            time.sleep(8)
        if r["status"] != "SUCCEEDED": print(n, "HATA", r.get("task_error"), flush=True); continue
        urllib.request.urlretrieve(r["result"]["rigged_character_fbx_url"], os.path.join(ROOT, "Builds", "meshy", "mrig", n + ".fbx"))
        print(n, "TAMAM", flush=True)
    except Exception as e: print(n, "HATA", e, flush=True)
print("BITTI", flush=True)
