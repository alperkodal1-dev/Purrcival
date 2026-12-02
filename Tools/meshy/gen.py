"""Meshy metinden-3D toplu üretim: önizleme → doku → GLB indir → Tools/gltf/prop.mjs ile işle.
Kullanım: MESHY_API_KEY=... python Tools/meshy/gen.py Ad1 Ad2 ...   (promptlar PROMPTS içinde)
Anahtar repoya yazılmaz; ortam değişkeninden okunur."""
import json, os, sys, time, subprocess, urllib.request

KEY = os.environ["MESHY_API_KEY"]
API = "https://api.meshy.ai/openapi/v2/text-to-3d"
STYLE = ("stylized hand-painted fantasy game asset, Warcraft 3 style, chunky proportions, warm colors, "
         "clean silhouette, single object centered, no ground plane, no background, game-ready")
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Builds", "meshy")

# ad: (prompt, hedef üçgen, doku promptu)
PROMPTS = {
    "VillageWall": ("medieval village stone wall segment, 4 meters long and 2 meters high, rough fieldstone base with a wooden palisade top, moss", 4000, "warm grey fieldstone, brown wood, green moss, hand-painted"),
    "Well": ("village stone well with round stone rim, small wooden shingle roof on two posts, rope and wooden bucket", 3000, "grey stone, warm brown wood, red shingles, hand-painted"),
    "Torch": ("standing medieval torch post, wooden pole, iron bowl brazier on top, no fire", 1500, "dark wood, black iron, hand-painted"),
    "Banner": ("tall wooden banner pole with a long blue cloth banner, golden crescent moon and cat paw emblem", 2000, "deep blue cloth, gold emblem, dark wood, hand-painted"),
    "MarketStall": ("small medieval market stall with striped red and cream awning, fish and cheese wheels on the wooden counter", 4000, "red and cream striped cloth, warm wood, hand-painted"),
    "Cart": ("wooden hand cart with two big wheels, grain sacks and a small lantern", 3000, "warm brown wood, beige sacks, iron bands, hand-painted"),
    # ---- Karakterler: T-poz (auto_rig.py ile iskelet + animasyon)
    "Villager_Baker": ("full body chubby cat villager baker, white apron and chef hat, holding a bread loaf, standing in T-pose, arms straight out to the sides", 6000, "cream and orange fur, white apron, hand-painted"),
    "Villager_Fisher": ("full body cat villager fisherman, straw hat, blue vest, rubber boots, standing in T-pose, arms straight out to the sides", 6000, "grey tabby fur, blue vest, yellow straw hat, hand-painted"),
    "Villager_Smith": ("full body muscular cat blacksmith, leather apron, thick gloves, standing in T-pose, arms straight out to the sides", 6000, "black fur, brown leather apron, hand-painted"),
    "Villager_Kid": ("full body small kitten child villager, oversized scarf, wooden toy sword on belt, standing in T-pose, arms straight out to the sides", 5000, "white and ginger fur, red scarf, hand-painted"),
    "CatGuard": ("full body cat town guard soldier, blue tabard with crescent moon, steel kettle helmet, round shield on back, standing in T-pose, arms straight out to the sides", 7000, "silver steel, deep blue tabard, gold moon, hand-painted"),
    "Rat_Archer": ("full body rat archer soldier, hooded ragged leather armor, quiver of crude arrows on back, standing in T-pose, arms straight out to the sides", 6000, "grey-brown fur, dark green hood, worn leather, hand-painted"),
    "Rat_Shield": ("full body bulky rat shield bearer, rusty iron plate armor, standing in T-pose, arms straight out to the sides", 6000, "dark brown fur, rusty iron, hand-painted"),
    "Badger_Warrior": ("full body stout badger dwarf warrior, braided beard fur, heavy iron armor with rune engravings, standing in T-pose, arms straight out to the sides", 7000, "black and white badger fur, dark iron, bronze runes, hand-painted"),
    "Badger_King": ("full body old badger dwarf king, long braided white beard, golden crown, fur cloak, ornate armor, standing in T-pose, arms straight out to the sides", 8000, "grey-white fur, gold crown, red fur cloak, hand-painted"),
    # ---- Fare ordusu
    "Catapult": ("medieval wooden siege catapult on four wooden wheels, long throwing arm raised with a bucket full of rocks at its end, twisted rope torsion base, crude rat army style with bone decorations and a red rag flag", 5000, "rough brown wood, frayed rope, bone white, hand-painted"),
    "RatTent": ("crude rat army war tent made of stitched patched hides on crooked poles, bone trophies hanging", 3000, "patched brown and grey hides, bone, hand-painted"),
    "RatPalisade": ("rat army spiked wooden palisade wall segment, sharpened crooked logs, rope bindings, 4 meters long", 3000, "dark rough wood, rope, hand-painted"),
    "RatWatchtower": ("crude rat army wooden watchtower on stilts, patched roof, ladder, red rat skull banner", 5000, "dark wood, red cloth, hand-painted"),
    "RatTotem": ("rat tribe totem pole with carved rat skulls, feathers and purple glowing gem on top", 3000, "bone, dark wood, purple glow, hand-painted"),
    # ---- Porsuk Klanı
    "BadgerForge": ("dwarven badger clan stone forge with anvil, glowing coals, bellows, hammers on a rack, under a stone and timber roof", 7000, "grey stone, dark iron, orange glowing coals, hand-painted"),
    "MineEntrance": ("dwarven mine entrance carved into a rock cliff, heavy timber frame, rune stone arch, minecart on rails coming out", 8000, "grey rock, brown timber, bronze runes, hand-painted"),
    "PawhavenGate": ("grand medieval cat village gatehouse: two round stone towers with steep red tiled conical roofs with little cat ear ornaments, connected by a crenellated stone arch with a golden crescent moon emblem, the archway is open and empty with no doors", 12000, "warm grey stone, red clay tiles, gold moon emblem, hand-painted"),
    # ---- Fısıldayan Orman Tapınağı + yol kenarı yeşilliği
    "TempleArch": ("grand ruined moon temple gate archway, two thick pale blue-grey stone pillars carved with crescent moons, curved stone arch on top with a glowing blue moonstone keystone, hanging ivy vines and moss, the passage is open", 9000, "pale blue-grey stone, green ivy and moss, glowing blue gem, hand-painted"),
    "TempleWall": ("ancient moon temple stone wall segment, 4 meters long, carved pale stone blocks with crescent reliefs, partly crumbled top, ivy and moss growing over it", 4000, "pale blue-grey stone, lush green ivy, hand-painted"),
    "Pillar": ("ancient moon temple column, pale blue-grey stone, carved crescent moon motifs, ivy vines wrapping around", 3000, "pale stone, green ivy, hand-painted"),
    "PillarBroken": ("broken ancient temple column snapped in half, rubble pieces at the base, pale stone, ivy and moss", 3000, "pale stone, green moss, hand-painted"),
    "Bush": ("round lush stylized bush with dense leaves and a few small berries", 1500, "vivid green leaves, red berries, hand-painted"),
    "FlowerPatch": ("small patch of colorful wild flowers and grass tufts, blue bellflowers, yellow daisies, pink blossoms", 2000, "bright green grass, colorful flowers, hand-painted"),
    "GrassClump": ("clump of tall stylized grass blades with two tiny white flowers", 1200, "fresh green grass, hand-painted"),
    # ---- Büyük mekânlar
    "CaveEntrance": ("huge ominous dragon cave entrance in a dark mountain cliff, giant jagged rock teeth around the opening, glowing purple crystals, bones at the threshold", 12000, "dark basalt rock, glowing purple crystals, bone, hand-painted"),
    "RatCastle": ("huge crude rat king fortress castle built from stolen stone and junk, crooked towers, spiked walls, giant rat skull over the gate, yellow banners", 14000, "dark grey stone, rusty iron, yellow and red cloth, hand-painted"),
    # B3 Fare Kral kalesi (Props.Wall "WallSegment" segment olarak dizer, Props.Tower "Tower")
    "WallSegment": ("medieval fortress curtain wall segment, 4 meters long and 4 meters high, thick dark grey stone blocks, crenellated battlements on top, two stone buttresses, an arrow slit, a tattered purple banner with a rat skull emblem hanging from the top, moss at the base, straight and symmetric so it tiles end to end", 5000, "dark grey weathered stone, purple cloth, green moss, hand-painted"),
    "Tower": ("round medieval fortress tower, dark grey stone, crenellated top ring under a steep pointed dark slate conical roof, narrow arrow slit windows with warm light, small purple rat skull banner on the roof spire", 6000, "dark grey stone, dark blue-grey slate roof, purple cloth, warm window glow, hand-painted"),
    "CheeseCrates": ("pile of broken wooden crates overflowing with stolen yellow cheese wheels, one crate tipped over, rope and a small rat-gnawed sack", 3000, "warm brown wood, bright yellow cheese, beige sack, hand-painted"),
    "DeadTree": ("twisted dead swamp tree, no leaves, crooked gnarled branches, hanging grey moss, rotten hollow trunk", 3000, "grey-brown rotten bark, pale green hanging moss, hand-painted"),
    "SwampReeds": ("clump of tall swamp reeds and cattails, a few broken bent stalks", 1500, "brown and olive green reeds, dark cattail heads, hand-painted"),
    "CreekRock": ("cluster of three smooth river rocks with wet moss patches", 1500, "grey-blue stone, bright green moss, hand-painted"),
    "Altar": ("ancient moon temple altar, pale stone table on a stepped base, carved crescent moons, a glowing blue moonstone in the center, ivy", 4000, "pale blue-grey stone, glowing blue gem, green ivy, hand-painted"),
    "TitleDiorama2": ("epic fantasy diorama: moonlit ruined cat temple on a cliff, giant glowing crescent moonstone floating above an altar, ancient cat knight statues, waterfall", 14000, "pale moonlit stone, glowing blue moonstone, green moss, hand-painted"),
}

def req(method, url, body=None):
    data = json.dumps(body).encode() if body is not None else None
    r = urllib.request.Request(url, data=data, method=method,
                               headers={"Authorization": "Bearer " + KEY, "Content-Type": "application/json"})
    with urllib.request.urlopen(r) as f:
        return json.load(f)

def wait(tid):
    while True:
        r = req("GET", f"{API}/{tid}")
        if r["status"] in ("SUCCEEDED", "FAILED", "CANCELED", "EXPIRED"):
            return r
        time.sleep(10)

def make(name):
    prompt, tris, tex = PROMPTS[name]
    p = req("POST", API, {"mode": "preview", "prompt": f"{prompt}. {STYLE}", "ai_model": "latest",
                          "topology": "triangle", "target_polycount": tris, "should_remesh": True})
    r = wait(p["result"])
    if r["status"] != "SUCCEEDED":
        print(name, "ONIZLEME", r["status"], r.get("task_error"), flush=True); return
    urllib.request.urlretrieve(r["thumbnail_url"], os.path.join(OUT, f"{name}_preview.png"))
    f = req("POST", API, {"mode": "refine", "preview_task_id": p["result"], "enable_pbr": False,
                          "texture_prompt": tex + ", Warcraft 3 style"})
    r = wait(f["result"])
    if r["status"] != "SUCCEEDED":
        print(name, "DOKU", r["status"], r.get("task_error"), flush=True); return
    glb = os.path.join(OUT, f"{name}.glb")
    urllib.request.urlretrieve(r["model_urls"]["glb"], glb)
    urllib.request.urlretrieve(r["thumbnail_url"], os.path.join(OUT, f"{name}_tex.png"))
    out = subprocess.run(["node", "Tools/gltf/prop.mjs", glb, name, str(tris)], cwd=ROOT, capture_output=True, text=True, shell=True)
    print(name, "TAMAM", (out.stdout or out.stderr).strip().splitlines()[-1:] , flush=True)

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for n in sys.argv[1:]:
        try: make(n)
        except Exception as e: print(n, "HATA", e, flush=True)
    print("BITTI", flush=True)
