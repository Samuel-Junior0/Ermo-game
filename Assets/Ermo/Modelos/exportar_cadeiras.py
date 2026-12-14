# Exporta as cadeiras do ônibus (Assets/Ermo/Modelos/cadeira onibus *.blend)
# para os OBJ que o interior do prólogo carrega de Resources.
#
#   blender --background --factory-startup --python exportar_cadeiras.py
#
# Escala real, origem no centro da base do conjunto e frente em +Z, para o
# PrologoBusInterior posicionar as unidades direto em (x, piso, fileira).
#
# Tecido (assento e encosto) usa "poltrona" e a estrutura usa "metal"; os
# nomes encontram as texturas do jogo (tex_poltrona.png / tex_metal.png).

import math
import os

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "Resources", "Ermo", "Rodoviaria", "Modelos"))
SCALE = .19          # o .blend está em ~2x; deixa cada assento com ~0.43 m
ROTATION_Z = 180.0   # frente do modelo (+Y no Blender) vira +Z na Unity

MODELS = (
    ("cadeira onibus dupla.blend", "CadeiraDupla"),
    ("cadeira onibus quintupla.blend", "CadeiraQuintupla"),
)

MTL = """# Gerado por Assets/Ermo/Modelos/exportar_cadeiras.py

newmtl poltrona
Kd 1.000 1.000 1.000
Ka 0 0 0
Ks 0 0 0
map_Kd tex_poltrona.png

newmtl metal
Kd 0.550 0.570 0.600
Ka 0 0 0
Ks 0 0 0
"""


def is_fabric(obj):
    size = obj.dimensions
    return (size.x > 1.5 and .4 < size.z < 1.0) or size.z > 3.0


def material(name):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
    mat.use_nodes = False
    mat.diffuse_color = (1, 1, 1, 1) if name == "poltrona" else (.55, .57, .60, 1)
    return mat


def bake(obj, matrix):
    obj.data.transform(matrix @ obj.matrix_world)
    obj.matrix_world = Matrix.Identity(4)
    obj.data.update()


def export(model, out_name):
    bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, model))
    for obj in list(bpy.data.objects):
        if obj.type in {"CAMERA", "LIGHT"}:
            bpy.data.objects.remove(obj, do_unlink=True)

    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    for obj in meshes:
        if obj.data.users > 1:
            obj.data = obj.data.copy()
        obj.data.materials.clear()
        obj.data.materials.append(material("poltrona" if is_fabric(obj) else "metal"))

    bpy.ops.object.select_all(action="DESELECT")
    for obj in meshes:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    seat = bpy.context.view_layer.objects.active
    seat.name = out_name
    bpy.ops.object.material_slot_remove_unused()

    transform = Matrix.Scale(SCALE, 4) @ Matrix.Rotation(math.radians(ROTATION_Z), 4, "Z")
    bake(seat, transform)

    low = Vector((1e9, 1e9, 1e9))
    high = Vector((-1e9, -1e9, -1e9))
    for vertex in seat.data.vertices:
        for axis in range(3):
            low[axis] = min(low[axis], vertex.co[axis])
            high[axis] = max(high[axis], vertex.co[axis])
    offset = Vector((-(low.x + high.x) * .5, -(low.y + high.y) * .5, -low.z))
    seat.data.transform(Matrix.Translation(offset))
    seat.data.update()

    obj_path = os.path.join(OUT, out_name + ".obj")
    bpy.ops.object.select_all(action="DESELECT")
    seat.select_set(True)
    bpy.ops.wm.obj_export(
        filepath=obj_path,
        forward_axis="NEGATIVE_Z",
        up_axis="Y",
        export_uv=True,
        export_normals=True,
        export_materials=True,
        export_triangulated_mesh=True,
        export_selected_objects=True,
        apply_modifiers=False,
        path_mode="AUTO",
    )
    with open(os.path.join(OUT, out_name + ".mtl"), "w", encoding="utf-8") as mtl:
        mtl.write(MTL)

    low += offset
    high += offset
    print("%s bbox x %.2f..%.2f  y %.2f..%.2f  z %.2f..%.2f" %
          (out_name, low.x, high.x, low.z, high.z, -high.y, -low.y))


for blend, name in MODELS:
    export(blend, name)
