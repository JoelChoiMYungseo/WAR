import bpy, bmesh, math
from mathutils import Matrix, Vector, Euler

OUT_FBX = r"C:\Git\Single\WAR\Assets\Art\Skyfold\Models"
OUT_BLEND = r"C:\Git\Single\WAR\Art_Source\Skyfold"

PAL = {
    # name: (rgba, emission strength)
    "Hull":   ((0.80, 0.82, 0.86, 1), 0),
    "Accent": ((0.95, 0.35, 0.10, 1), 0),
    "Canopy": ((0.10, 0.20, 0.38, 1), 0),
    "Glow":   ((0.30, 0.85, 1.00, 1), 4.0),
    "Dark":   ((0.16, 0.17, 0.20, 1), 0),
    "EHull":  ((0.22, 0.20, 0.25, 1), 0),
    "EAccent":((0.85, 0.10, 0.12, 1), 0),
    "EGlow":  ((1.00, 0.25, 0.10, 1), 5.0),
    "Deck":   ((0.30, 0.32, 0.36, 1), 0),
    "Navy":   ((0.45, 0.50, 0.56, 1), 0),
    "Yellow": ((0.95, 0.80, 0.15, 1), 0),
    "Sea":    ((0.05, 0.20, 0.45, 1), 0),
    "Wood":   ((0.22, 0.16, 0.12, 1), 0),
    "Metal":  ((0.35, 0.37, 0.42, 1), 0),
}

def get_mat(name, prefix="SKY_"):
    full = prefix + name
    m = bpy.data.materials.get(full)
    if m: return m
    m = bpy.data.materials.new(full)
    m.use_nodes = True
    col, em = PAL[name]
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = col
    b.inputs["Roughness"].default_value = 0.6
    if em:
        for k in ("Emission Color", "Emission"):
            if k in b.inputs:
                b.inputs[k].default_value = col; break
        if "Emission Strength" in b.inputs:
            b.inputs["Emission Strength"].default_value = em
    m.diffuse_color = col
    return m

def R(rot):
    return Euler([math.radians(a) for a in rot], 'XYZ').to_matrix().to_4x4()

class Model:
    def __init__(self, name):
        self.name = name; self.bm = bmesh.new(); self.mats = []

    def mi(self, mat):
        if mat not in self.mats: self.mats.append(mat)
        return self.mats.index(mat)

    def _tag(self, n0, mat):
        self.bm.faces.ensure_lookup_table()
        i = self.mi(mat)
        for f in self.bm.faces[n0:]: f.material_index = i

    def prim(self, kind, loc, scale, rot=(0,0,0), mat="Hull", mirror=False, seg=6, axis="y", r2=None):
        if mirror:
            self.prim(kind, loc, scale, rot, mat, False, seg, axis, r2)
            loc = (-loc[0], loc[1], loc[2]); rot = (rot[0], -rot[1], -rot[2]); mirror = False
        sx, sy, sz = scale
        if kind in ("cyl", "cone") and axis == "y":
            S = Matrix.Diagonal((sx, sz, sy, 1)); base = R((-90, 0, 0))
        else:
            S = Matrix.Diagonal((sx, sy, sz, 1)); base = Matrix.Identity(4)
        M = Matrix.Translation(loc) @ R(rot) @ base @ S
        n0 = len(self.bm.faces); bm = self.bm
        if kind == "box":
            bmesh.ops.create_cube(bm, size=1.0, matrix=M)
        elif kind == "cyl":
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=0.5, radius2=0.5, depth=1.0, matrix=M)
        elif kind == "cone":
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=0.5, radius2=(0.0 if r2 is None else r2), depth=1.0, matrix=M)
        elif kind == "sph":
            bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=max(3, seg // 2 + 1), radius=0.5, matrix=M)
        self._tag(n0, mat)

    def poly(self, pts, z0, z1, plane="xy", loc=(0,0,0), rot=(0,0,0), mat="Hull", mirror=False):
        """pts: 2D polygon (CCW) in plane; extruded between z0..z1 along the plane normal."""
        if mirror:
            self.poly(pts, z0, z1, plane, loc, rot, mat, False)
            pts = [(-p[0], p[1]) for p in reversed(pts)]
            if plane == "yz": pts = [(p[0], p[1]) for p in pts]  # yz mirror handled via loc/rot only
            loc = (-loc[0], loc[1], loc[2]); rot = (rot[0], -rot[1], -rot[2])
        def v3(p, t):
            if plane == "xy": return Vector((p[0], p[1], t))
            if plane == "yz": return Vector((t, p[0], p[1]))
            return Vector((p[0], t, p[1]))  # xz
        M = Matrix.Translation(loc) @ R(rot)
        n0 = len(self.bm.faces)
        a = [self.bm.verts.new(M @ v3(p, z0)) for p in pts]
        b = [self.bm.verts.new(M @ v3(p, z1)) for p in pts]
        n = len(pts)
        # orientation: build then recalc normals
        self.bm.faces.new(a); self.bm.faces.new(b)
        for i in range(n):
            j = (i + 1) % n
            self.bm.faces.new((a[i], a[j], b[j], b[i]))
        fs = self.bm.faces[n0:]
        bmesh.ops.recalc_face_normals(self.bm, faces=list(fs))
        self._tag(n0, mat)

    def finish(self, collection=None):
        bm = self.bm
        bmesh.ops.triangulate(bm, faces=bm.faces[:])
        bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        me = bpy.data.meshes.new(self.name)
        bm.to_mesh(me); tris = len(me.polygons); bm.free()
        for m in self.mats: me.materials.append(get_mat(m))
        ob = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(ob)
        return ob

def export_fbx(objs, fname):
    import os
    os.makedirs(OUT_FBX, exist_ok=True)
    for o in bpy.context.selected_objects: o.select_set(False)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT_FBX, fname), use_selection=True,
        global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
        axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', add_leaf_bones=False,
        object_types={'MESH'}, bake_space_transform=False)

def info(o):
    d = o.dimensions
    return "%s tris=%d size=%.3fx%.3fx%.3f mats=%d" % (o.name, len(o.data.polygons), d.x, d.y, d.z, len(o.data.materials))
