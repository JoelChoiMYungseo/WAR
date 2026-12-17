# 런7: 무텍스처 소스 .blend(Skyfold_Models_src.blend) 재구성. Blender에서 exec.
# 기존 pretex.blend(드론·건쉽·보스·디오라마·미사일 등 지오메트리 원본)에서 가져오고, Hover(다리 제거)·Frigate(경량)는 스크립트로 재생성.
import bpy
B = r"C:\Git\Single\WAR\Art_Source\Skyfold"
exec(open(B + r"\scripts\skylib.py", encoding="utf-8-sig").read())
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
    for d in list(coll): coll.remove(d)
KEEP = ["Fighter_Jet", "Carrier", "Dio_Base", "Dio_Sea", "Dio_GlassDome", "Enemy_Drone", "Enemy_Gunship", "Boss_Fortress", "Missile", "Enemy_AAGun", "Enemy_Jammer", "Boss_Battery"]
with bpy.data.libraries.load(B + r"\Skyfold_Models_pretex.blend") as (src, dst):
    dst.objects = [n for n in src.objects if n in KEEP]
for o in dst.objects: bpy.context.scene.collection.objects.link(o)
s1 = open(B + r"\scripts\skymodels1.py", encoding="utf-8-sig").read()
exec(s1[s1.index("def fighter_common"):s1.index("def build_jet")] + s1[s1.index("def build_hover"):s1.index("def build_carrier")])
build_hover().location = (0.45, -0.1, 0.3)
ONLY = {"Enemy_Frigate"}
exec(open(B + r"\scripts\skymodels3.py", encoding="utf-8-sig").read())
for o in bpy.data.objects: o.pop("tex_done", None)
bpy.ops.wm.save_as_mainfile(filepath=B + r"\Skyfold_Models_src.blend", copy=True)
print(sorted((o.name, len(o.data.polygons), len(o.data.materials)) for o in bpy.data.objects))
