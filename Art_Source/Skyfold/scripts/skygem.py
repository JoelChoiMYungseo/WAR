# 런7: Gemini 타일 알베도(Art_Source\Skyfold\gemini_tile\*_tile1024.png)를 박스(트라이플래너) 투영으로 모델에 입혀 굽고,
# 노말은 다중 스케일 높이맵 합성으로 만든다. Blender(numpy만 사용)에서 exec. 소스: Skyfold_Models_src.blend 의 무텍스처 오브젝트.
#  사용:  exec(skytex.py); exec(skygem.py); run_gem_all(); export_all()
import bpy, os, math
import numpy as np
exec(open(r"C:\Git\Single\WAR\Art_Source\Skyfold\scripts\skytex.py", encoding="utf-8-sig").read())

TILE_DIR = r"C:\Git\Single\WAR\Art_Source\Skyfold\gemini_tile"
# obj: (타일, 타일 월드크기=최대치수×f, 타일색을 그대로 쓰는 슬롯, 슬롯 색 덮어쓰기, 톤, 해상도, fbx, 텍스처명)
GEM = {
 "Fighter_Jet":   ("hull_ally", 0.9, {"Hull"}, {"Accent": (0.93, 0.90, 0.82)}, "ally", 512, "Fighter_Jet", "Fighter_Jet"),
 "Fighter_Hover": ("hull_ally", 0.9, {"Hull"}, {"Accent": (0.93, 0.90, 0.82)}, "ally", 512, "Fighter_Hover", "Fighter_Hover"),
 "Carrier":       ("carrier_deck", 0.5, {"Navy", "Deck", "Hull"}, {}, "ally", 1024, "Carrier", "Carrier"),
 "Dio_Base":      ("diorama_base", 0.5, {"Wood", "Metal"}, {}, "prop", 1024, "Diorama_Base", "Diorama_Base"),
 "Enemy_Drone":   ("hull_enemy", 0.9, {"EHull"}, {}, "enemy", 512, "Enemy_Drone", "Enemy_Drone"),
 "Enemy_Gunship": ("hull_enemy", 0.9, {"EHull"}, {}, "enemy", 512, "Enemy_Gunship", "Enemy_Gunship"),
 "Enemy_AAGun":   ("hull_enemy", 0.9, {"EHull"}, {}, "enemy", 512, "Enemy_AAGun", "Enemy_AAGun"),
 "Enemy_Frigate": ("hull_enemy", 0.9, {"EHull"}, {}, "enemy", 512, "Enemy_Frigate", "Enemy_Frigate"),
 "Enemy_Jammer":  ("hull_enemy", 0.9, {"EHull"}, {}, "enemy", 512, "Enemy_Jammer", "Enemy_Jammer"),
 "Boss_Battery":  ("hull_enemy", 0.9, {"EHull"}, {}, "enemy", 512, "Boss_Battery", "Boss_Battery"),
 "Boss_Fortress": ("fortress_boss", 0.5, {"EHull"}, {}, "enemy", 1024, "Boss_Fortress", "Boss_Fortress"),
 "Missile":       ("props_metal", 0.9, {"MissileW"}, {}, "ally", 512, "Missile", "Missile"),
}
NORMAL_STRENGTH = 0.7     # 1024 기준(0.5 정도면 은은). 해상도에 비례해 자동 보정
W = dict(groove=1.0, rivet=0.55, micro=0.30, cavity=0.45, plate=0.45, proc=0.20)   # 다중 스케일 가중치

_tile_cache = {}
def load_tile(name):
    if name in _tile_cache: return _tile_cache[name]
    im = bpy.data.images.load(os.path.join(TILE_DIR, name + "_tile1024.png"), check_existing=True)
    im.colorspace_settings.name = "sRGB"
    px = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(px)
    px = px.reshape(-1, 4)
    mean_lin = float((px[:, 0] * 0.2126 + px[:, 1] * 0.7152 + px[:, 2] * 0.0722).mean())
    _tile_cache[name] = (im, mean_lin); return _tile_cache[name]

def detail_gem(mat, role, cfg, maxdim):
    tile, tf, gem_roles, overrides, tone, res, _, _ = cfg
    im, mean_lin = load_tile(tile)
    nt = mat.node_tree; N = nt.nodes; L = nt.links
    b = next(n for n in N if n.type == "BSDF_PRINCIPLED")
    base = tuple(b.inputs["Base Color"].default_value)[:3]
    glow = role in ("Glow", "EGlow")
    tc = N.new("ShaderNodeTexCoord"); mp = N.new("ShaderNodeMapping")
    s = 1.0 / (maxdim * tf); mp.inputs["Scale"].default_value = (s, s, s)
    L.new(tc.outputs["Object"], mp.inputs["Vector"])
    ti = N.new("ShaderNodeTexImage"); ti.image = im; ti.projection = "BOX"; ti.projection_blend = 0.25
    ti.extension = "REPEAT"; ti.interpolation = "Linear"
    L.new(mp.outputs["Vector"], ti.inputs["Vector"])
    bw = N.new("ShaderNodeRGBToBW"); L.new(ti.outputs["Color"], bw.inputs["Color"])
    lum_lin = bw.outputs["Val"]
    lum_s = math_(N, L, "POWER", lum_lin, 0.4545, clamp=True)
    # 색
    if role in gem_roles:
        color = ti.outputs["Color"]
    elif glow:
        color = base
    else:
        col0 = overrides.get(role, base)
        mod = maprange(N, L, math_(N, L, "DIVIDE", lum_lin, max(mean_lin, 1e-4)), 0.2, 1.8, 0.6, 1.3)
        color = mixc(N, L, 0.65, col0, col0)   # placeholder to get a color socket
        n = color.node; n.blend_type = "MULTIPLY"; L.new(mod, n.inputs[7]); n.inputs[0].default_value = 0.65
        color = n.outputs[2]
    if isinstance(color, tuple):
        b.inputs["Base Color"].default_value = (*color, 1)
    else:
        L.new(color, b.inputs["Base Color"])
    # 러프니스: 타일이 어두울수록 거칠고, 밝은 도장/금속은 매끈
    rbase = 0.62 if tone == "enemy" else (0.45 if tone == "ally" else 0.55)
    r = math_(N, L, "MULTIPLY_ADD", lum_s, -0.45, rbase + 0.18, clamp=True)
    L.new(r, b.inputs["Roughness"])
    # 팩: R=타일 명도(지각), G=미세 절차 높이(약한 스크래치+미세 노이즈)
    tc2 = mp.outputs["Vector"]
    fn = N.new("ShaderNodeTexNoise"); fn.inputs["Scale"].default_value = 60.0; fn.inputs["Detail"].default_value = 3.0
    L.new(tc2, fn.inputs["Vector"])
    sn = N.new("ShaderNodeTexNoise"); sn.inputs["Scale"].default_value = 1.0; sn.inputs["Detail"].default_value = 2.0
    m2 = N.new("ShaderNodeMapping"); m2.inputs["Scale"].default_value = (70 / (maxdim * tf) * (maxdim * tf), 3, 70)
    m2.inputs["Scale"].default_value = (70.0, 3.0, 70.0)
    L.new(tc2, m2.inputs["Vector"]); L.new(m2.outputs["Vector"], sn.inputs["Vector"])
    scratch = maprange(N, L, sn.outputs["Fac"], 0.62, 0.68, 0.0, 1.0)
    g = math_(N, L, "MULTIPLY_ADD", fn.outputs["Fac"], 0.5, 0.25)
    g = math_(N, L, "MULTIPLY_ADD", scratch, -0.2, g, clamp=True)
    cmb = N.new("ShaderNodeCombineColor")
    if glow: cmb.inputs["Red"].default_value = 0.5; cmb.inputs["Green"].default_value = 0.5   # 발광부는 평평하게
    else: L.new(lum_s, cmb.inputs["Red"]); L.new(g, cmb.inputs["Green"])
    return b, cmb, glow

def gblur(a, sigma):
    h, w = a.shape; fy = np.fft.fftfreq(h)[:, None]; fx = np.fft.rfftfreq(w)[None, :]
    k = np.exp(-2 * (math.pi ** 2) * sigma ** 2 * (fx ** 2 + fy ** 2))
    return np.fft.irfft2(np.fft.rfft2(a) * k, s=a.shape).astype(np.float32)
def shift_op(a, k, fn):
    r = k // 2; out = a.copy()
    for d in range(-r, r + 1):
        if d: out = fn(out, np.roll(a, d, 0))
    o2 = out.copy()
    for d in range(-r, r + 1):
        if d: o2 = fn(o2, np.roll(out, d, 1))
    return o2
def tophat(a, k):
    opened = shift_op(shift_op(a, k, np.minimum), k, np.maximum)
    return a - opened

def compose(res, lum, g, ao, rough):
    """다중 스케일 높이 합성 → 노말. 배열은 Blender 순서(행 증가 = v 위쪽)."""
    sc = res / 1024.0
    fine = gblur(lum, 0.8 * sc)
    # (a) 큰 패널 단차·패널라인 홈: 국소 평균보다 어두운 좁은 선
    local = gblur(lum, 9 * sc); groove = np.clip((local - gblur(lum, 1.4 * sc)) * 5.0, 0, 1)
    # (b) 리벳·볼트 돌기: 작은 밝은 점(탑햇)
    k = 5 if res <= 512 else 9
    rivet = np.clip(tophat(fine, k) * 7.0, 0, 1)
    # (c) 미세 스크래치·거친 표면
    micro = (lum - gblur(lum, 2.0 * sc)) * 2.0 + (g - 0.5) * 1.5
    # (d) AO 캐비티 + 패널 톤 단차
    cavity = (ao - 1.0)
    plate = gblur(lum, 14 * sc) - gblur(lum, 60 * sc)
    H = -W["groove"] * groove + W["rivet"] * rivet + W["micro"] * micro + W["cavity"] * cavity + W["plate"] * plate * 3.0 + W["proc"] * (g - 0.5)
    S = NORMAL_STRENGTH * sc
    dx = (np.roll(H, -1, 1) - np.roll(H, 1, 1)) * 0.5
    dv = (np.roll(H, -1, 0) - np.roll(H, 1, 0)) * 0.5      # +v(위) 방향 기울기
    nx, ny, nz = -dx * S * 4.0, -dv * S * 4.0, np.ones_like(H)
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz)
    n = np.stack([nx * inv * 0.5 + 0.5, ny * inv * 0.5 + 0.5, nz * inv * 0.5 + 0.5], -1)
    rough2 = np.clip(rough + 0.22 * groove - 0.1 * rivet, 0.05, 1.0)
    return n, rough2, groove, rivet

def _pack_pass(ob, cmbs, im):
    """슬롯 머티리얼의 Emission을 (타일명도, 절차높이) 팩으로 바꿔 EMIT 베이크."""
    saved = []
    for slot, (b, cmb, glow) in zip(ob.material_slots, cmbs):
        nt = slot.material.node_tree
        ec = b.inputs["Emission Color"]; es = b.inputs["Emission Strength"]
        saved.append((ec.default_value[:], es.default_value, [l.from_socket for l in ec.links]))
        for l in list(ec.links): nt.links.remove(l)
        nt.links.new(cmb.outputs["Color"], ec); es.default_value = 1.0
    bake_pass(ob, "EMIT", im)
    for slot, (b, cmb, glow), (col, st, frm) in zip(ob.material_slots, cmbs, saved):
        nt = slot.material.node_tree; ec = b.inputs["Emission Color"]
        for l in list(ec.links): nt.links.remove(l)
        ec.default_value = col; b.inputs["Emission Strength"].default_value = st
        for f in frm: nt.links.new(f, ec)

def process_gem(oname):
    cfg = GEM[oname]; tile, tf, gem_roles, ovr, tone, res, fbx, tex = cfg
    ob = bpy.data.objects[oname]
    if ob.get("tex_done"): print("skip", oname); return
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 1; sc.cycles.device = "CPU"
    maxdim = max(ob.dimensions)
    bevel(ob, tone); smart_uv(ob)
    cmbs = []
    for slot in ob.material_slots:
        role = slot.material.name[4:]
        cmbs.append(detail_gem(slot.material, role, cfg, maxdim))
        b = cmbs[-1][0]
        if cmbs[-1][2]:   # 글로우: 실제 이미션 색은 원본 색 유지
            b.inputs["Emission Strength"].default_value = 1.0
        else:
            b.inputs["Emission Strength"].default_value = 0.0
    os.makedirs(TEX_DIR, exist_ok=True)
    alb = new_img(tex + "_albedo", res, False); rou = new_img(tex + "_rough", res, True)
    emi = new_img(tex + "_emit", res, False); pak = new_img(tex + "_pack", res, True); aoi = new_img(tex + "_ao", res, True)
    has_emit = any(c[2] for c in cmbs)
    bake_pass(ob, "DIFFUSE", alb); bake_pass(ob, "ROUGHNESS", rou)
    if has_emit: bake_pass(ob, "EMIT", emi)
    w = sc.world or bpy.data.worlds.new("W"); sc.world = w
    w.light_settings.distance = maxdim * 0.05; sc.cycles.samples = 24
    bake_pass(ob, "AO", aoi); sc.cycles.samples = 1
    _pack_pass(ob, cmbs, pak)
    n_ = res * res * 4
    def rd(im):
        a = np.empty(n_, np.float32); im.pixels.foreach_get(a); return a.reshape(res, res, 4)
    A, R, P, AO = rd(alb), rd(rou), rd(pak), rd(aoi)
    nrm, rough2, groove, rivet = compose(res, P[..., 0], P[..., 1], AO[..., 0], R[..., 0])
    rgb = np.clip(A[..., :3] * (0.62 + 0.38 * AO[..., :3]), 0, 1)             # AO 캐비티 살짝 곱
    out = np.concatenate([rgb, (0.0 if tone == "glass" else 1.0) + np.zeros((res, res, 1), np.float32)], -1)
    out[..., 3] = np.clip(1.0 - rough2, 0, 1)                                 # 알파 = 스무스니스
    nimg = new_img(tex + "_normal", res, True)
    nimg.pixels.foreach_set(np.concatenate([nrm, np.ones((res, res, 1), np.float32)], -1).ravel())
    alb.pixels.foreach_set(out.ravel())
    rimg = rou; rimg.pixels.foreach_set(np.concatenate([np.repeat(rough2[..., None], 3, -1), np.ones((res, res, 1), np.float32)], -1).ravel())
    for im, suf, ok in ((alb, "albedo", True), (nimg, "normal", True), (rimg, "rough", True), (emi, "emit", has_emit)):
        if ok:
            im.filepath_raw = os.path.join(TEX_DIR, "%s_%s.png" % (tex, suf)); im.file_format = "PNG"; im.save()
    print(oname, "normal std", float(nrm[..., :2].std()), "groove%", float((groove > .3).mean()), "rivet%", float((rivet > .3).mean()))
    for im in (pak, aoi): bpy.data.images.remove(im)
    # 단일 머티리얼(Blender 뷰용)
    mat = bpy.data.materials.get("SKY_" + tex) or bpy.data.materials.new("SKY_" + tex)
    mat.use_nodes = True; nt = mat.node_tree
    for n in list(nt.nodes):
        if n.type not in ("BSDF_PRINCIPLED", "OUTPUT_MATERIAL"): nt.nodes.remove(n)
    p = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    ta = nt.nodes.new("ShaderNodeTexImage"); ta.image = alb; nt.links.new(ta.outputs["Color"], p.inputs["Base Color"])
    tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = nimg; nm_ = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(tn.outputs["Color"], nm_.inputs["Color"]); nt.links.new(nm_.outputs["Normal"], p.inputs["Normal"])
    ob.data.materials.clear(); ob.data.materials.append(mat)
    for pl in ob.data.polygons: pl.material_index = 0
    ob["tex_done"] = True

def run_gem_all():
    for o in GEM: process_gem(o)
    for o in ("Dio_Sea", "Dio_GlassDome"): process(o)   # 바다·유리는 기존 절차적 파이프라인 유지
