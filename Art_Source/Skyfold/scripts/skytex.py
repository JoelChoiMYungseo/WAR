# 런5: 단색 → 알베도/노말/러프니스(/이미션) 텍스처 파이프라인. Blender에서 exec.
# 대상 오브젝트는 이미 씬에 있어야 함(skymodels1/2/3 실행 후). 베벨+UV+절차적 노드 Bake+FBX 재출력.
# 1회 처리한 오브젝트는 custom prop "tex_done"으로 건너뜀(재처리하려면 skymodels*.py로 재생성).
# 알베도 PNG의 알파 = 스무스니스(1-러프니스) → Unity URP Lit "Smoothness Source: Albedo Alpha". (유리 제외)
import bpy, bmesh, math, os
import numpy as np
exec(open(r"C:\Git\Single\WAR\Art_Source\Skyfold\scripts\skylib.py", encoding="utf8").read())

TEX_DIR = r"C:\Git\Single\WAR\Assets\Art\Skyfold\Textures"
# obj: (텍스처 베이스명, 해상도, 종류, FBX명)
JOBS = {
 "Fighter_Jet": ("Fighter_Jet", 512, "ally", "Fighter_Jet"), "Fighter_Hover": ("Fighter_Hover", 512, "ally", "Fighter_Hover"),
 "Carrier": ("Carrier", 1024, "ally", "Carrier"),
 "Dio_Base": ("Diorama_Base", 1024, "prop", "Diorama_Base"), "Dio_Sea": ("Diorama_Sea", 512, "sea", "Diorama_Base"),
 "Dio_GlassDome": ("Diorama_Dome", 512, "glass", "Diorama_Base"),
 "Enemy_Drone": ("Enemy_Drone", 512, "enemy", "Enemy_Drone"), "Enemy_Gunship": ("Enemy_Gunship", 512, "enemy", "Enemy_Gunship"),
 "Boss_Fortress": ("Boss_Fortress", 1024, "enemy", "Boss_Fortress"), "Missile": ("Missile", 512, "ally", "Missile"),
 "Enemy_AAGun": ("Enemy_AAGun", 512, "enemy", "Enemy_AAGun"), "Enemy_Frigate": ("Enemy_Frigate", 512, "enemy", "Enemy_Frigate"),
 "Enemy_Jammer": ("Enemy_Jammer", 512, "enemy", "Enemy_Jammer"), "Boss_Battery": ("Boss_Battery", 512, "enemy", "Boss_Battery"),
}

def nm(N, L, t, **kw):
    n = N.new(t)
    for k, v in kw.items(): setattr(n, k, v)
    return n
def math_(N, L, op, a=None, b=None, c=None, clamp=False):
    n = N.new("ShaderNodeMath"); n.operation = op; n.use_clamp = clamp
    for i, v in enumerate((a, b, c)):
        if v is None: continue
        if isinstance(v, (int, float)): n.inputs[i].default_value = v
        else: L.new(v, n.inputs[i])
    return n.outputs[0]
def maprange(N, L, val, a0, a1, b0, b1):
    n = N.new("ShaderNodeMapRange"); n.clamp = True
    L.new(val, n.inputs["Value"])
    for k, v in (("From Min", a0), ("From Max", a1), ("To Min", b0), ("To Max", b1)): n.inputs[k].default_value = v
    return n.outputs["Result"]
def mixc(N, L, fac, a, b):
    n = N.new("ShaderNodeMix"); n.data_type = "RGBA"; n.blend_type = "MIX"
    if isinstance(fac, (int, float)): n.inputs[0].default_value = fac
    else: L.new(fac, n.inputs[0])
    for i, v in ((6, a), (7, b)):
        if isinstance(v, tuple): n.inputs[i].default_value = (v[0], v[1], v[2], 1)
        else: L.new(v, n.inputs[i])
    return n.outputs[2]

def detail(mat, kind, maxdim):
    """원본 단색 머티리얼에 패널라인·리벳·스크래치·노후 마스크를 얹어 Bake 소스로 만든다."""
    nt = mat.node_tree; N = nt.nodes; L = nt.links
    b = next(n for n in N if n.type == "BSDF_PRINCIPLED")
    base = tuple(b.inputs["Base Color"].default_value)[:3]
    em = 0.0
    if "Emission Strength" in b.inputs: em = b.inputs["Emission Strength"].default_value
    tc = N.new("ShaderNodeTexCoord"); s = 1.0 / maxdim
    def mapping(sc):
        m = N.new("ShaderNodeMapping"); m.inputs["Scale"].default_value = (sc[0]*s, sc[1]*s, sc[2]*s)
        L.new(tc.outputs["Object"], m.inputs["Vector"]); return m.outputs["Vector"]
    v = mapping((1, 1, 1))
    vor = N.new("ShaderNodeTexVoronoi"); vor.feature = "DISTANCE_TO_EDGE"; vor.inputs["Scale"].default_value = 5.0 if kind != "sea" else 3.0
    L.new(v, vor.inputs["Vector"])
    lines = maprange(N, L, vor.outputs["Distance"], 0.018, 0.045, 1.0, 0.0)          # 패널 이음선(1=홈)
    rv = N.new("ShaderNodeTexVoronoi"); rv.feature = "F1"; rv.inputs["Scale"].default_value = 38.0
    L.new(v, rv.inputs["Vector"])
    dots = maprange(N, L, rv.outputs["Distance"], 0.10, 0.20, 1.0, 0.0)
    near = maprange(N, L, vor.outputs["Distance"], 0.06, 0.12, 1.0, 0.0)
    rivets = math_(N, L, "MULTIPLY", dots, near)                                      # 이음선 근처 리벳
    sn = N.new("ShaderNodeTexNoise"); sn.inputs["Scale"].default_value = 1.0; sn.inputs["Detail"].default_value = 2.0
    L.new(mapping((90, 4, 90)), sn.inputs["Vector"])
    scratch = maprange(N, L, sn.outputs["Fac"], 0.60, 0.66, 0.0, 1.0)                 # 기수 방향 스크래치
    gn = N.new("ShaderNodeTexNoise"); gn.inputs["Scale"].default_value = 4.5; gn.inputs["Detail"].default_value = 5.0
    L.new(v, gn.inputs["Vector"])
    grime = maprange(N, L, gn.outputs["Fac"], 0.42, 0.72, 0.0, 1.0)                   # 노후 얼룩
    fn = N.new("ShaderNodeTexNoise"); fn.inputs["Scale"].default_value = 70.0; fn.inputs["Detail"].default_value = 3.0
    L.new(v, fn.inputs["Vector"])
    dark = tuple(c * 0.30 for c in base); light = tuple(min(1, c * 1.35 + 0.04) for c in base)
    enemy = kind == "enemy"
    if kind == "sea":
        c = mixc(N, L, grime, base, (0.14, 0.42, 0.62))          # 수면 밝은 얼룩
        c = mixc(N, L, math_(N, L, "MULTIPLY", scratch, 0.8), c, (0.95, 0.80, 0.65))  # 노을 반사 줄무늬
        rbase = 0.25
    elif kind == "glass":
        c = mixc(N, L, grime, base, (0.75, 0.85, 0.95)); rbase = 0.08
    else:
        c = mixc(N, L, math_(N, L, "MULTIPLY", lines, 0.65), base, dark)
        c = mixc(N, L, math_(N, L, "MULTIPLY", rivets, 0.8), c, light)
        c = mixc(N, L, math_(N, L, "MULTIPLY", scratch, 0.7), c, (0.62, 0.60, 0.58) if enemy else (0.88, 0.88, 0.90))
        if enemy:
            c = mixc(N, L, math_(N, L, "MULTIPLY", grime, 0.55), c, (0.10, 0.055, 0.03))        # 그을음·녹(위협 톤)
            rn = N.new("ShaderNodeTexNoise"); rn.inputs["Scale"].default_value = 9.0; rn.inputs["Detail"].default_value = 3.0
            L.new(mapping((1, 1, 1)), rn.inputs["Vector"])
            rust = maprange(N, L, rn.outputs["Fac"], 0.60, 0.68, 0.0, 0.5)
            c = mixc(N, L, rust, c, (0.55, 0.20, 0.06))
        else:
            c = mixc(N, L, math_(N, L, "MULTIPLY", grime, 0.18), c, (0.60, 0.42, 0.28))          # 노을 먼지
        rbase = 0.65 if enemy else 0.42
    r = math_(N, L, "MULTIPLY_ADD", grime, 0.30, rbase)
    r = math_(N, L, "MULTIPLY_ADD", scratch, -0.35, r)
    r = math_(N, L, "MULTIPLY_ADD", lines, 0.10, r, clamp=True)
    h = math_(N, L, "MULTIPLY_ADD", lines, -1.0, 0.5)
    h = math_(N, L, "MULTIPLY_ADD", rivets, 0.7, h)
    h = math_(N, L, "MULTIPLY_ADD", scratch, -0.4, h)
    h = math_(N, L, "MULTIPLY_ADD", fn.outputs["Fac"], 0.25 if kind != "glass" else 0.6, h)
    if kind == "sea": h = math_(N, L, "MULTIPLY_ADD", gn.outputs["Fac"], 1.2, h)
    bump = N.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = 1.0
    bump.inputs["Distance"].default_value = maxdim * 0.03
    L.new(h, bump.inputs["Height"]); L.new(bump.outputs["Normal"], b.inputs["Normal"])
    L.new(c, b.inputs["Base Color"]); L.new(r, b.inputs["Roughness"])
    if em:
        L.new(c, b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = 1.0
    else:
        b.inputs["Emission Strength"].default_value = 0.0

def smart_uv(ob):
    for o in bpy.context.selected_objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(80), island_margin=0.003, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")

def bevel(ob, kind):
    if kind in ("sea", "glass"): return
    md = max(ob.dimensions)
    m = ob.modifiers.new("bv", "BEVEL"); m.width = md * 0.010; m.segments = 1; m.limit_method = "ANGLE"; m.angle_limit = math.radians(80)
    t = ob.modifiers.new("tri", "TRIANGULATE")
    for o in bpy.context.selected_objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.modifier_apply(modifier="bv"); bpy.ops.object.modifier_apply(modifier="tri")
    for p in ob.data.polygons: p.use_smooth = False

def new_img(name, res, data):
    im = bpy.data.images.get(name)
    if im: bpy.data.images.remove(im)
    im = bpy.data.images.new(name, res, res, alpha=True)
    im.colorspace_settings.name = "Non-Color" if data else "sRGB"
    return im

def bake_pass(ob, btype, im):
    for slot in ob.material_slots:
        nt = slot.material.node_tree
        n = nt.nodes.get("BAKE") or nt.nodes.new("ShaderNodeTexImage"); n.name = "BAKE"
        n.image = im; nt.nodes.active = n; n.select = True
    for o in bpy.context.selected_objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    r = bpy.context.scene.render.bake
    r.use_pass_direct = False; r.use_pass_indirect = False; r.use_pass_color = True; r.margin = 6
    r.normal_space = "TANGENT"
    bpy.ops.object.bake(type=btype)

def process(oname):
    tex, res, kind, fbx = JOBS[oname]
    ob = bpy.data.objects[oname]
    if ob.get("tex_done"): print("skip", oname); return
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 1; sc.cycles.device = "CPU"
    maxdim = max(ob.dimensions)
    bevel(ob, kind); smart_uv(ob)
    for slot in ob.material_slots: detail(slot.material, kind, maxdim)
    os.makedirs(TEX_DIR, exist_ok=True)
    alb = new_img(tex + "_albedo", res, False); nor = new_img(tex + "_normal", res, True)
    rou = new_img(tex + "_rough", res, True); emi = new_img(tex + "_emit", res, False)
    bake_pass(ob, "DIFFUSE", alb); bake_pass(ob, "NORMAL", nor); bake_pass(ob, "ROUGHNESS", rou)
    has_emit = any(s.material.name.startswith(("SKY_Glow", "SKY_EGlow")) for s in ob.material_slots)
    if has_emit: bake_pass(ob, "EMIT", emi)
    n = res * res * 4
    a = np.empty(n, dtype=np.float32); alb.pixels.foreach_get(a)
    rr = np.empty(n, dtype=np.float32); rou.pixels.foreach_get(rr)
    a[3::4] = 1.0 if kind == "glass" else np.clip(1.0 - rr[0::4], 0, 1)    # 알베도 알파 = 스무스니스
    alb.pixels.foreach_set(a)
    nn = np.empty(n, dtype=np.float32); nor.pixels.foreach_get(nn); nn[3::4] = 1.0; nor.pixels.foreach_set(nn)
    rr[3::4] = 1.0; rou.pixels.foreach_set(rr)
    for im, suf, ok in ((alb, "albedo", True), (nor, "normal", True), (rou, "rough", True), (emi, "emit", has_emit)):
        if not ok: continue
        im.filepath_raw = os.path.join(TEX_DIR, "%s_%s.png" % (tex, suf)); im.file_format = "PNG"; im.save()
    print(oname, "normal std", float(nn.reshape(-1, 4)[:, :3].std()), "alb mean", float(a.reshape(-1, 4)[:, :3].mean()))
    # 단일 머티리얼로 교체(Blender 뷰용). Unity에선 이름 SKY_<tex>로 리맵.
    old = [s.material for s in ob.material_slots]
    mat = bpy.data.materials.get("SKY_" + tex) or bpy.data.materials.new("SKY_" + tex)
    mat.use_nodes = True; nt = mat.node_tree
    for n_ in list(nt.nodes):
        if n_.type != "BSDF_PRINCIPLED" and n_.type != "OUTPUT_MATERIAL": nt.nodes.remove(n_)
    p = next(n_ for n_ in nt.nodes if n_.type == "BSDF_PRINCIPLED")
    ta = nt.nodes.new("ShaderNodeTexImage"); ta.image = alb; nt.links.new(ta.outputs["Color"], p.inputs["Base Color"])
    tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = nor; nm_ = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(tn.outputs["Color"], nm_.inputs["Color"]); nt.links.new(nm_.outputs["Normal"], p.inputs["Normal"])
    tr = nt.nodes.new("ShaderNodeTexImage"); tr.image = rou; nt.links.new(tr.outputs["Color"], p.inputs["Roughness"])
    ob.data.materials.clear(); ob.data.materials.append(mat)
    for pl in ob.data.polygons: pl.material_index = 0
    ob["tex_done"] = True
    return old

def run(names):
    for nme in names: process(nme)

def export_all():
    groups = {}
    for o, (tex, res, kind, fbx) in JOBS.items(): groups.setdefault(fbx, []).append(o)
    for fbx, objs in groups.items():
        obs = [bpy.data.objects[o] for o in objs]; locs = [tuple(o.location) for o in obs]
        for o in obs: o.location = (0, 0, 0)
        export_fbx(obs, fbx + ".fbx")
        for o, l in zip(obs, locs): o.location = l
        print("fbx", fbx, [info(o) for o in obs])
    for m in list(bpy.data.materials):
        if m.users == 0: bpy.data.materials.remove(m)
    bpy.ops.wm.save_mainfile()
