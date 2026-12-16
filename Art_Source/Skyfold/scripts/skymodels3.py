# 런3: 부족한 적 4종. 기존 씬을 지우지 않고 추가(같은 이름은 교체). Blender에서 exec.
exec(open(r"C:\Git\Single\WAR\Art_Source\Skyfold\scripts\skylib.py", encoding="utf8").read())

# Blender 기준: 기수 +Y, 위 +Z (Unity로 가면 +Z/+Y)
def build_aa():  # E3 대공포 (원점=받침대 바닥 중심, 고정 포대)
    M = Model("Enemy_AAGun")
    M.prim("cyl", (0, 0, 0.003), (0.046, 0.046, 0.006), mat="EHull", axis="z", seg=8)
    M.prim("cyl", (0, 0, 0.0075), (0.034, 0.034, 0.003), mat="EAccent", axis="z", seg=8)
    M.prim("cyl", (0, 0, 0.014), (0.016, 0.016, 0.012), mat="EHull", axis="z", seg=6)
    M.prim("box", (0, 0.002, 0.024), (0.030, 0.030, 0.014), mat="EHull")
    M.prim("box", (0, 0.017, 0.022), (0.022, 0.008, 0.008), mat="EAccent")
    # 쌍포 (위로 35도)
    M.prim("cyl", (0.0075, 0.030, 0.034), (0.005, 0.040, 0.005), rot=(35, 0, 0), mat="Dark", seg=5, mirror=True)
    M.prim("cyl", (0.0075, 0.0475, 0.0445), (0.0065, 0.004, 0.0065), rot=(35, 0, 0), mat="EGlow", seg=5, mirror=True)
    # 레이더 접시 + 센서
    M.prim("cyl", (0, -0.012, 0.038), (0.003, 0.003, 0.012), mat="Dark", axis="z", seg=4)
    M.prim("cyl", (0, -0.012, 0.047), (0.020, 0.004, 0.020), rot=(20, 0, 0), mat="EAccent", seg=8)
    M.prim("sph", (0, 0.012, 0.0335), (0.008, 0.008, 0.006), mat="EGlow", seg=6)
    return M.finish()

def build_frigate():  # E4 호위함 (원점=수면 중심, 흘수선 아래 포함)
    M = Model("Enemy_Frigate")
    hull = [(0, 0.075), (0.012, 0.055), (0.017, 0.020), (0.017, -0.050), (0.013, -0.070), (-0.013, -0.070), (-0.017, -0.050), (-0.017, 0.020), (-0.012, 0.055)]
    M.poly(hull, -0.009, 0.0, mat="EHull")
    deck = [(0, 0.078), (0.014, 0.056), (0.019, 0.020), (0.019, -0.050), (0.014, -0.072), (-0.014, -0.072), (-0.019, -0.050), (-0.019, 0.020), (-0.014, 0.056)]
    M.poly(deck, 0.0, 0.004, mat="Dark")
    M.poly([(0.019, 0.020), (0.019, -0.050), (0.0195, -0.050), (0.0195, 0.020)], 0.0, 0.004, mat="EAccent", mirror=True)
    # 함교
    M.prim("box", (0, -0.012, 0.0095), (0.020, 0.034, 0.011), mat="EHull")
    M.prim("box", (0, -0.006, 0.0165), (0.016, 0.020, 0.005), mat="EHull")
    M.prim("box", (0, 0.002, 0.0165), (0.014, 0.0025, 0.003), mat="EGlow")
    M.prim("cyl", (0, -0.016, 0.027), (0.002, 0.002, 0.018), mat="Dark", axis="z", seg=4)
    M.prim("box", (0, -0.016, 0.031), (0.018, 0.0025, 0.004), mat="EAccent")
    # 대공 미사일 발사기 (좌우 2기, 위로 기울임)
    M.prim("box", (0.008, 0.030, 0.0085), (0.008, 0.022, 0.005), rot=(18, 0, 0), mat="EAccent", mirror=True)
    M.prim("box", (0.008, 0.038, 0.0105), (0.005, 0.004, 0.004), rot=(18, 0, 0), mat="EGlow", mirror=True)
    # 함수 포탑 / 함미 CIWS
    M.prim("cyl", (0, 0.055, 0.007), (0.010, 0.010, 0.006), mat="EHull", axis="z", seg=6)
    M.prim("cyl", (0, 0.062, 0.0075), (0.003, 0.012, 0.003), mat="Dark", seg=4)
    M.prim("cyl", (0, -0.052, 0.008), (0.009, 0.009, 0.008), mat="EHull", axis="z", seg=6)
    M.prim("box", (0, -0.072, 0.003), (0.028, 0.002, 0.004), mat="EGlow")
    return M.finish()

def build_ecm():  # E5 교란기 (원점=기체 중심)
    M = Model("Enemy_Jammer")
    M.prim("cyl", (0, 0, 0), (0.026, 0.026, 0.007), mat="EHull", axis="z", seg=8)
    M.prim("cyl", (0, 0, 0.0035), (0.016, 0.016, 0.003), mat="EAccent", axis="z", seg=8)
    M.prim("sph", (0, 0, 0.007), (0.014, 0.014, 0.010), mat="EGlow", seg=8)
    M.prim("sph", (0, 0, -0.005), (0.012, 0.012, 0.006), mat="Dark", seg=6)
    # 안테나 4방향 + 끝단 글로우
    for a in (45, 135, 225, 315):
        M.prim("cone", (0, 0, 0), (0.003, 0.022, 0.003), rot=(0, 0, a), mat="Dark", seg=4, r2=0.2)
    # 전방 접시 / 후방 날개
    M.prim("cyl", (0, 0.016, 0.002), (0.014, 0.004, 0.014), rot=(80, 0, 0), mat="EAccent", seg=8)
    M.poly([(0.011, -0.006), (0.030, -0.014), (0.030, -0.020), (0.011, -0.016)], -0.0008, 0.0008, mat="EAccent", mirror=True)
    M.prim("box", (0.030, -0.017, 0), (0.003, 0.003, 0.003), mat="EGlow", mirror=True)
    return M.finish()

def build_battery():  # 보스 포대 (원점=장착면 바닥 중심. 보스 위 오프셋 위치에 프리팹 자식으로 배치)
    M = Model("Boss_Battery")
    M.prim("cyl", (0, 0, 0.003), (0.040, 0.040, 0.006), mat="EHull", axis="z", seg=8)
    M.prim("cyl", (0, 0, 0.007), (0.030, 0.030, 0.003), mat="EAccent", axis="z", seg=8)
    M.prim("box", (0, 0, 0.0145), (0.026, 0.030, 0.012), mat="EHull")
    M.poly([(-0.013, -0.015), (0.013, -0.015), (0.010, 0.016), (-0.010, 0.016)], 0.0205, 0.0215, mat="EAccent")
    M.prim("box", (0, 0.017, 0.015), (0.022, 0.006, 0.008), mat="Dark")
    # 중포 쌍열 (살짝 앙각)
    M.prim("cyl", (0.0065, 0.036, 0.0175), (0.006, 0.040, 0.006), rot=(12, 0, 0), mat="Dark", seg=5, mirror=True)
    M.prim("cyl", (0.0065, 0.0585, 0.0205), (0.008, 0.005, 0.008), rot=(12, 0, 0), mat="EGlow", seg=5, mirror=True)
    # 측면 장갑 + 센서
    M.prim("box", (0.016, -0.002, 0.013), (0.003, 0.022, 0.014), rot=(0, 0, 0), mat="EAccent", mirror=True)
    M.prim("sph", (0, -0.014, 0.022), (0.007, 0.007, 0.005), mat="EGlow", seg=6)
    return M.finish()

NEW = (("Enemy_AAGun", build_aa, (-0.55, 0.25, 0.0)), ("Enemy_Frigate", build_frigate, (-0.55, 0.0, 0.0)),
       ("Enemy_Jammer", build_ecm, (-0.55, -0.15, 0.2)), ("Boss_Battery", build_battery, (-0.55, -0.3, 0.0)))
for fn, b, pos in NEW:
    old = bpy.data.objects.get(fn)
    if old: bpy.data.objects.remove(old, do_unlink=True)
    o = b()
    export_fbx([o], fn + ".fbx")   # 원점에서 내보낸 뒤 배치
    o.location = pos
    print(info(o))
if bpy.data.filepath:
    bpy.ops.wm.save_mainfile()
else:
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND + r"\Skyfold_Models.blend")
print("saved", bpy.data.filepath)

