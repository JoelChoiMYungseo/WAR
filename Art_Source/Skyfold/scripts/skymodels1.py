exec(open(r"C:\Users\user\AppData\Local\Temp\claude\s\518545753700\scratchpad\skylib.py", encoding="utf8").read())
# clean scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
for m in list(bpy.data.materials): bpy.data.materials.remove(m)

def fighter_common(M, prefix=""):
    M.prim("cyl", (0, -0.005, 0), (0.016, 0.050, 0.012), mat="Hull", seg=6)
    M.prim("cone", (0, 0.0325, 0), (0.016, 0.026, 0.012), mat="Hull", seg=6, r2=0.0)
    M.prim("sph", (0, 0.010, 0.0075), (0.008, 0.018, 0.007), mat="Canopy", seg=6)
    M.prim("box", (0.009, 0.004, -0.006), (0.006, 0.022, 0.005), mat="Dark", mirror=True)
    # canards
    M.poly([(0.006, 0.020), (0.016, 0.012), (0.016, 0.009), (0.006, 0.008)], -0.0005, 0.0005, mat="Hull", mirror=True)

def build_jet():
    M = Model("Fighter_Jet")
    fighter_common(M)
    wing = [(0.007, 0.016), (0.038, -0.022), (0.038, -0.029), (0.007, -0.030)]
    M.poly(wing, -0.001, 0.001, mat="Hull", mirror=True)
    M.poly([(0.034, -0.016), (0.038, -0.022), (0.038, -0.029), (0.0335, -0.025)], -0.0011, 0.0011, mat="Accent", mirror=True)
    # twin fins
    M.poly([(-0.014, 0.006), (-0.026, 0.021), (-0.033, 0.021), (-0.032, 0.006)], -0.0008, 0.0008, plane="yz", loc=(0.011, 0, 0.004), mat="Hull", mirror=True)
    M.poly([(-0.026, 0.021), (-0.033, 0.021), (-0.0325, 0.016), (-0.0275, 0.016)], -0.0009, 0.0009, plane="yz", loc=(0.011, 0, 0.004), mat="Accent", mirror=True)
    M.poly([(0.006, -0.028), (0.020, -0.038), (0.020, -0.042), (0.006, -0.040)], -0.0006, 0.0006, mat="Hull", mirror=True)
    M.prim("cyl", (0.007, -0.030, 0), (0.011, 0.022, 0.009), mat="Dark", mirror=True)
    M.prim("cyl", (0.007, -0.0425, 0), (0.009, 0.003, 0.007), mat="Glow", mirror=True)
    M.prim("box", (0, 0.002, 0.0095), (0.004, 0.030, 0.0012), mat="Accent")
    return M.finish()

def build_hover():
    M = Model("Fighter_Hover")
    fighter_common(M)
    w = [(0.0, 0.016), (0.031, -0.022), (0.031, -0.029), (0.0, -0.030)]
    tip = [(0.027, -0.016), (0.031, -0.022), (0.031, -0.029), (0.0265, -0.025)]
    M.poly(w, -0.001, 0.001, loc=(0.007, 0, 0), rot=(0, 68, 0), mat="Hull", mirror=True)
    M.poly(tip, -0.0011, 0.0011, loc=(0.007, 0, 0), rot=(0, 68, 0), mat="Accent", mirror=True)
    M.poly([(-0.014, 0.006), (-0.026, 0.021), (-0.033, 0.021), (-0.032, 0.006)], -0.0008, 0.0008, plane="yz", loc=(0.011, 0, 0.004), mat="Hull", mirror=True)
    M.poly([(-0.026, 0.021), (-0.033, 0.021), (-0.0325, 0.016), (-0.0275, 0.016)], -0.0009, 0.0009, plane="yz", loc=(0.011, 0, 0.004), mat="Accent", mirror=True)
    # vertical thruster pods (hover)
    M.prim("cyl", (0.014, -0.010, -0.004), (0.011, 0.011, 0.016), mat="Dark", axis="z", mirror=True)
    M.prim("cyl", (0.014, -0.010, -0.0135), (0.009, 0.009, 0.0025), mat="Glow", axis="z", mirror=True)
    M.prim("cyl", (0, -0.034, 0), (0.012, 0.012, 0.010), mat="Dark", axis="z")  # rear engine, tilted down
    M.prim("cyl", (0, -0.0345, -0.0065), (0.009, 0.009, 0.002), mat="Glow", axis="z")
    # landing legs
    M.prim("cyl", (0, 0.022, -0.010), (0.002, 0.002, 0.010), mat="Dark", axis="z", seg=4)
    M.prim("cyl", (0.012, -0.020, -0.011), (0.002, 0.002, 0.012), mat="Dark", axis="z", seg=4, mirror=True)
    M.prim("box", (0, 0.002, 0.0095), (0.004, 0.030, 0.0012), mat="Accent")
    return M.finish()

def build_carrier():
    M = Model("Carrier")
    hull = [(0, 0.200), (0.026, 0.165), (0.038, 0.100), (0.042, -0.100), (0.036, -0.190), (-0.036, -0.190), (-0.042, -0.100), (-0.038, 0.100), (-0.026, 0.165)]
    M.poly(hull, -0.022, 0.010, mat="Navy")
    M.poly([(0.0, 0.205), (0.050, 0.150), (0.062, 0.060), (0.058, -0.150), (0.040, -0.195), (-0.040, -0.195), (-0.050, -0.100), (-0.050, 0.100), (-0.030, 0.170)], 0.010, 0.016, mat="Deck")
    # centre line + angled deck line + landing bars
    for i in range(9):
        M.prim("box", (0.0, -0.17 + i * 0.04, 0.0162), (0.003, 0.018, 0.0008), mat="Yellow")
    M.prim("box", (0.030, -0.02, 0.0163), (0.0025, 0.19, 0.0008), mat="Hull", rot=(0, 0, -6))
    for y in (-0.11, -0.13, -0.15):
        M.prim("box", (0.004, y, 0.0163), (0.050, 0.002, 0.0008), mat="Hull")
    # island
    M.prim("box", (-0.040, -0.040, 0.026), (0.020, 0.050, 0.020), mat="Navy")
    M.prim("box", (-0.040, -0.030, 0.040), (0.016, 0.030, 0.012), mat="Navy")
    M.prim("cyl", (-0.040, -0.025, 0.056), (0.003, 0.003, 0.025), mat="Dark", axis="z", seg=5)
    M.prim("box", (-0.040, -0.025, 0.070), (0.020, 0.003, 0.006), mat="Dark")
    M.prim("sph", (-0.040, -0.045, 0.049), (0.008, 0.008, 0.005), mat="Glow", seg=6)
    # elevators / gun turrets / lights
    M.prim("box", (0.048, 0.030, 0.0165), (0.012, 0.030, 0.001), mat="Dark", mirror=False)
    M.prim("box", (-0.020, 0.080, 0.0165), (0.014, 0.026, 0.001), mat="Dark")
    M.prim("box", (0.050, -0.090, 0.0165), (0.012, 0.026, 0.001), mat="Dark")
    for y in (0.10, 0.02, -0.06, -0.14):
        M.prim("cyl", (0.058, y, 0.014), (0.006, 0.006, 0.006), mat="Dark", axis="z", seg=5)
    # stern glow lights / bow lights
    M.prim("box", (0, -0.1935, 0.003), (0.050, 0.002, 0.004), mat="Glow")
    M.prim("cyl", (0.0, 0.196, 0.013), (0.004, 0.004, 0.003), mat="Glow", axis="z", seg=5)
    # bulb bow + keel
    M.poly([(0.0, 0.150), (0.016, 0.120), (0.020, -0.060), (-0.020, -0.060), (-0.016, 0.120)], -0.040, -0.022, mat="Hull")
    return M.finish()

objs = {}
for fn, b in (("Fighter_Jet", build_jet), ("Fighter_Hover", build_hover), ("Carrier", build_carrier)):
    o = b(); objs[fn] = o
    export_fbx([o], fn + ".fbx")
    print(info(o))
