import bpy
import math
import os
import uuid
from mathutils import Vector

ROOT = "/mnt/sata1/Projetos-Github/ermo"
BLEND_DIR = os.path.join(ROOT, "Assets/Ermo/Modelos/Toboga")
FBX_DIR = os.path.join(ROOT, "Assets/Ermo/Resources/Ermo/Toboga")
PREVIEW_DIR = os.path.join(BLEND_DIR, "Previews")
POOL_EDGE_Y = 0.0
EXIT_HEIGHT = 1.20
TIP_INTO_POOL = 0.30
RADIUS = 1.12


def material(name, color, rough=.88, metallic=0.0, alpha=1.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*color, alpha)
        bsdf.inputs["Roughness"].default_value = rough
        bsdf.inputs["Metallic"].default_value = metallic
    m.diffuse_color = (*color, alpha)
    if alpha < 1.0:
        try:
            m.blend_method = "BLEND"
        except Exception:
            pass
        try:
            m.surface_render_method = "DITHERED"
        except Exception:
            pass
    return m


def collection(name, parent=None):
    c = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    parent = parent or bpy.context.scene.collection
    if parent.children.get(c.name) is None:
        parent.children.link(c)
    return c


def mesh_object(name, verts, faces, mat, coll):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    if mat is not None:
        ob.data.materials.append(mat)
    return ob


def box(name, center, size, mat, coll):
    cx, cy, cz = center
    sx, sy, sz = size
    hx, hy, hz = sx / 2, sy / 2, sz / 2
    v = [
        (cx - hx, cy - hy, cz - hz), (cx + hx, cy - hy, cz - hz),
        (cx + hx, cy + hy, cz - hz), (cx - hx, cy + hy, cz - hz),
        (cx - hx, cy - hy, cz + hz), (cx + hx, cy - hy, cz + hz),
        (cx + hx, cy + hy, cz + hz), (cx - hx, cy + hy, cz + hz),
    ]
    f = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    return mesh_object(name, v, f, mat, coll)


def beam(name, a, b, radius, mat, coll, sides=10):
    a, b = Vector(a), Vector(b)
    d = b - a
    length = d.length
    if length < 1e-5:
        return None
    d.normalize()
    up = Vector((0, 0, 1)) if abs(d.z) < .95 else Vector((1, 0, 0))
    right = d.cross(up).normalized()
    up2 = right.cross(d).normalized()
    verts, faces = [], []
    for k in (0, 1):
        c = a if k == 0 else b
        for i in range(sides):
            ang = i * math.tau / sides
            verts.append(tuple(c + right * (math.cos(ang) * radius) + up2 * (math.sin(ang) * radius)))
    for i in range(sides):
        j = (i + 1) % sides
        faces.append((i, j, sides + j, sides + i))
    verts.append(tuple(a)); verts.append(tuple(b))
    ca, cb = 2 * sides, 2 * sides + 1
    for i in range(sides):
        j = (i + 1) % sides
        faces.append((ca, j, i))
        faces.append((cb, sides + i, sides + j))
    ob = mesh_object(name, verts, faces, mat, coll)
    return ob


def bezier(p0, p1, p2, p3, t):
    u = 1 - t
    return (p0 * (u ** 3) + p1 * (3 * u * u * t) + p2 * (3 * u * t * t) + p3 * (t ** 3))


def build_path(cfg):
    h = cfg["height"]
    radius = cfg["radius"]
    turns = cfg["turns"]
    # the helix sits beside the stair tower, not around it, so the
    # concrete stairs and mureta stay visible from the deck
    # keep the helix clear of the 8 m stair tower (x=-4..4)
    center = Vector((5.5 + radius, -9, 0))
    end_angle = math.pi / 2
    start_angle = end_angle - math.tau * turns
    platform_edge = Vector((0, -5, h))
    spiral_start = Vector((center.x + radius * math.cos(start_angle),
                           center.y + radius * math.sin(start_angle), h))
    pts = []
    for i in range(9):
        pts.append(platform_edge.lerp(spiral_start, i / 8))
    n = 160
    for i in range(1, n + 1):
        t = i / n
        a = start_angle + t * (end_angle - start_angle)
        z = h - t * (h - 4.0)
        pts.append(Vector((center.x + radius * math.cos(a), center.y + radius * math.sin(a), z)))
    end = Vector((center.x, -4, 4.0))
    p1 = Vector((4.0, -2.4, 1.2))
    p2 = Vector((0, -0.05, 1.2))
    tip = Vector((0, TIP_INTO_POOL, EXIT_HEIGHT))
    for i in range(1, 49):
        pts.append(bezier(end, p1, p2, tip, i / 48))
    return pts


def tube_mesh(cfg, pts, mat, coll):
    sides = 24
    open_at = cfg.get("open_at", 1.0)
    verts, faces = [], []
    for i, p in enumerate(pts):
        if i == 0:
            tangent = pts[1] - pts[0]
        elif i == len(pts) - 1:
            tangent = pts[-1] - pts[-2]
        else:
            tangent = pts[i + 1] - pts[i - 1]
        tangent.normalize()
        up = Vector((0, 0, 1))
        if abs(tangent.dot(up)) > .97:
            up = Vector((0, 1, 0))
        right = tangent.cross(up).normalized()
        up2 = right.cross(tangent).normalized()
        u = i / (len(pts) - 1)
        if open_at >= .999:
            arc0, arc1 = 0.0, math.tau
        else:
            frac = max(0.0, min(1.0, (u - open_at) / max(0.001, 1.0 - open_at)))
            frac = frac * frac * (3 - 2 * frac)
            arc0 = 0.0
            arc1 = math.tau - math.pi * frac
        for j in range(sides + 1):
            a = arc0 + (arc1 - arc0) * (j / sides)
            verts.append(tuple(p + right * (math.cos(a) * RADIUS) + up2 * (math.sin(a) * RADIUS)))
        if i == 0:
            continue
        base = i * (sides + 1)
        prev = (i - 1) * (sides + 1)
        for j in range(sides):
            faces.append((prev + j, prev + j + 1, base + j + 1, base + j))
    return mesh_object("Toboga_Calha", verts, faces, mat, coll)


def sloped_wall(name, x, y0, y1, z0, z1, height, thick, mat, coll):
    hy = thick / 2
    v = [
        (x - hy, y0, z0), (x + hy, y0, z0), (x + hy, y1, z1), (x - hy, y1, z1),
        (x - hy, y0, z0 + height), (x + hy, y0, z0 + height),
        (x + hy, y1, z1 + height), (x - hy, y1, z1 + height),
    ]
    f = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    mesh_object(name, v, f, mat, coll)


def build_stairs(cfg, concrete, dark, steel, coll):
    h = cfg["height"]
    flights = cfg["flights"]
    rise = h / (flights * cfg["steps_per_flight"])
    x_east, x_west = 1.55, -1.55
    y_south, y_north = -5.55, -12.35
    step_w = 2.25
    for f in range(flights):
        forward = f % 2 == 0
        x = x_east if forward else x_west
        y0 = y_south if forward else y_north
        y1 = y_north if forward else y_south
        base = h * f / flights
        run_y = (y1 - y0) / cfg["steps_per_flight"]
        for i in range(cfg["steps_per_flight"]):
            y = y0 + run_y * (i + .5)
            z = base + rise * (i + 1)
            box("Degrau", (x, y, z - rise * .5), (step_w, abs(run_y) + .01, rise), concrete, coll)
            box("Espelho", (x, y + (-abs(run_y) * .5 if forward else abs(run_y) * .5),
                            z - rise * .5), (step_w, .06, rise), concrete, coll)
        # continuous stringers and handrails
        for side in (-1, 1):
            xs = x + side * step_w * .5
            beam("Longarina", (xs, y0, base + .08), (xs, y1, base + h / flights - .08), .11, concrete, coll)
            beam("Corrimao", (xs, y0, base + 1.05), (xs, y1, base + h / flights + .95), .055, steel, coll)
            for k in range(7):
                tt = k / 6
                yy = y0 + (y1 - y0) * tt
                zz = base + (h / flights) * tt
                beam("Balaustre", (xs, yy, zz), (xs, yy, zz + 1.02), .035, steel, coll)
        # low continuous mureta along the outer edge of this flight
        xm = x + (step_w * .5 + .18) * (1 if forward else -1)
        sloped_wall("Mureta escada", xm, y0, y1, base, base + h / flights, .70, .22, dark, coll)
        beam("Capeamento mureta", (xm, y0, base + .74), (xm, y1, base + h / flights + .74), .16, concrete, coll)
        if f < flights - 1:
            z = base + h / flights
            box("Patamar", (0, y1, z - .1), (4.6, 1.55, .2), concrete, coll)
            for side in (-2.25, 2.25):
                box("Mureta patamar", (side, y1, z + .35), (.18, 1.5, .7), dark, coll)
                box("Capeamento patamar", (side, y1, z + .74), (.3, 1.55, .12), concrete, coll)
            for side in (-1.55, 1.55):
                beam("Apoio patamar", (side, y1, 0), (side, y1, z - .15), .16, concrete, coll)


def build_tower(cfg, concrete, dark, steel, coll):
    h = cfg["height"]
    # Open concrete frame: the stairs and their mureta stay visible from the
    # deck. Solid tower walls used to hide them and looked like a gray block.
    for x in (-3.7, 3.7):
        for y in (-12.7, -5.3):
            beam("Pilar torre", (x, y, 0), (x, y, h - .2), .20, concrete, coll)
    box("Plataforma", (0, -9, h - .1), (8.2, 8.2, .22), concrete, coll)
    # a low continuous mureta around the top platform, leaving the flume mouth
    for a, b in (((-3.9, -12.9), (-3.9, -5.1)), ((3.9, -12.9), (3.9, -5.1)),
                 ((-3.9, -12.9), (3.9, -12.9))):
        beam("Mureta plataforma", (a[0], a[1], h + .55), (b[0], b[1], h + .55), .12, dark, coll)
        beam("Capeamento plataforma", (a[0], a[1], h + 1.08), (b[0], b[1], h + 1.08), .16, concrete, coll)
    # guard rail on the open deck side, beside the flume mouth
    beam("Guarda-corpo", (-3.9, -5.1, h + 1.0), (3.9, -5.1, h + 1.0), .05, steel, coll)
    for k in range(7):
        x = -3.9 + 7.8 * k / 6
        beam("Balaustre plataforma", (x, -5.1, h), (x, -5.1, h + 1.0), .03, steel, coll)


def build_supports(pts, concrete, coll):
    # concrete portal frames under the flume; never over the pool.
    last = None
    for i in range(8, len(pts) - 12, 16):
        p = pts[i]
        if p.y > -0.85:
            continue
        tangent = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        up = Vector((0, 0, 1))
        if abs(tangent.dot(up)) > .97:
            up = Vector((0, 1, 0))
        right = tangent.cross(up).normalized()
        for side in (-1, 1):
            foot = p + right * side * 1.55
            foot.z = 0
            top = p + right * side * 1.55
            top.z = p.z - RADIUS - .08
            if top.z > .30:
                beam("Pilar de apoio", foot, top, .18, concrete, coll)
        beam("Travessa de apoio", p + right * -1.55, p + right * 1.55, .14, concrete, coll)
        last = p
    # one last frame right at the deck edge, never beyond it
    if last is not None:
        p = Vector((0, -1.15, EXIT_HEIGHT + .55))
        for side in (-1, 1):
            beam("Pilar de borda", (side * 1.45, p.y, 0), (side * 1.45, p.y, p.z), .18, concrete, coll)
        beam("Travessa de borda", (-1.5, p.y, p.z), (1.5, p.y, p.z), .14, concrete, coll)


def add_pool_reference(coll, water):
    # Rectangular reference with its edge exactly on y=0. Only the tube tip
    # (y=+0.30) may cross this line.
    v = [(-8, 0, .01), (8, 0, .01), (8, 12, .01), (-8, 12, .01)]
    f = [(0, 1, 2, 3)]
    mesh_object("Referencia_Piscina", v, f, water, coll)


def save_and_export(name, model_coll):
    bpy.context.scene.render.engine = "BLENDER_EEVEE"
    blend_path = os.path.join(BLEND_DIR, name + ".blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    # export only the model (pool reference stays in the .blend)
    bpy.ops.object.select_all(action="DESELECT")
    for ob in model_coll.objects:
        ob.select_set(True)
    for ob in bpy.data.collections:
        if ob.name == "_Reference":
            for child in ob.objects:
                child.select_set(False)
    bpy.context.view_layer.objects.active = next((o for o in model_coll.objects if o.type == "MESH"), None)
    fbx_path = os.path.join(FBX_DIR, name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=fbx_path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=True, object_types={"MESH", "EMPTY"})
    meta = os.path.join(FBX_DIR, name + ".fbx.meta")
    template_path = os.path.join(ROOT, "Assets/Ermo/Resources/Ermo/escada_piscina.fbx.meta")
    tpl = open(template_path, "r").read()
    import re
    tpl = re.sub(r"guid: [0-9a-f]+", "guid: " + uuid.uuid4().hex, tpl, count=1)
    tpl = tpl.replace("isReadable: 0", "isReadable: 1")
    open(meta, "w").write(tpl)
    return blend_path, fbx_path


def build_variant(cfg):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene_coll = bpy.context.scene.collection
    model = collection("Toboga", scene_coll)
    ref = collection("_Reference", scene_coll)
    concrete = material("Concreto", (.58, .56, .52))
    dark = material("Concreto escuro", (.42, .40, .37))
    steel = material("Metal", (.62, .66, .68), metallic=.6, rough=.35)
    shell = material("Tubo laranja", (1.0, .33, .02), rough=.55)
    water = material("Agua referencia", (.10, .55, .68), rough=.2, alpha=.55)

    pts = build_path(cfg)
    tube_mesh(cfg, pts, shell, model)
    build_tower(cfg, concrete, dark, steel, model)
    build_stairs(cfg, concrete, dark, steel, model)
    build_supports(pts, concrete, model)
    add_pool_reference(ref, water)

    # sockets for the Unity side
    for name, p, forward in (("Exit_Socket", (0, POOL_EDGE_Y, EXIT_HEIGHT), (0, 1, 0)),
                             ("Entry_Socket", (0, -5, cfg["height"]), (0, 1, 0))):
        e = bpy.data.objects.new(name, None)
        e.location = p
        e.rotation_mode = "QUATERNION"
        e.rotation_quaternion = Vector(forward).to_track_quat("Y", "Z")
        model.objects.link(e)

    # preview: iso + side, with the pool reference visible
    bpy.ops.object.camera_add(location=(28, -34, 22))
    cam = bpy.context.object
    cam.name = "Preview camera"
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 34
    cam.rotation_euler = (math.radians(60), 0, math.radians(43))
    bpy.context.scene.camera = cam
    bpy.ops.object.light_add(type="SUN", location=(12, -20, 30))
    sun = bpy.context.object
    sun.data.energy = 3.0
    sun.rotation_euler = (math.radians(50), 0, math.radians(35))
    scene = bpy.context.scene
    scene.render.resolution_x = 900
    scene.render.resolution_y = 900
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = os.path.join(PREVIEW_DIR, cfg["name"] + "_iso.png")
    bpy.ops.render.render(write_still=True)
    cam.location = (0, -46, 15)
    cam.rotation_euler = (math.radians(82), 0, 0)
    cam.data.ortho_scale = 38
    scene.render.filepath = os.path.join(PREVIEW_DIR, cfg["name"] + "_side.png")
    bpy.ops.render.render(write_still=True)

    return save_and_export(cfg["name"], model)


def main():
    os.makedirs(BLEND_DIR, exist_ok=True)
    os.makedirs(FBX_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    variants = [
        dict(name="Toboga_Alta", height=12.5, turns=2.5, radius=6.0, flights=3, steps_per_flight=18, open_at=1.0),
        dict(name="Toboga_Curvada", height=10.5, turns=3.5, radius=7.0, flights=2, steps_per_flight=24, open_at=1.0),
        dict(name="Toboga_Aberta", height=9.5, turns=2.0, radius=6.0, flights=2, steps_per_flight=22, open_at=.62),
    ]
    for cfg in variants:
        print("BUILD", cfg["name"], build_variant(cfg))


main()
