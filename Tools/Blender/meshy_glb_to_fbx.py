"""Convert a Meshy GLB (fal's Meshy endpoints only return GLB, and the project has no GLB importer) into the FBX +
texture set the other Meshy pieces use.

Usage (Blender 5.1):
  blender -b --factory-startup --python Tools/Blender/meshy_glb_to_fbx.py -- <in.glb> <out folder> <MeshName>

Writes <MeshName>.fbx (one joined mesh named MeshName, Meshy's custom normals kept) and the embedded images as
<MeshName>_BaseColor.png, <MeshName>_Normal.png and <MeshName>_ORM.png (glTF metallicRoughness: G = roughness,
B = metallic). Turn the ORM into Unity's MetallicSmoothness (R = metallic, A = 1 - roughness) with
Tools/Blender/orm_to_unity.py.

Unity import settings for the FBX: Normals = Import, Tangents = Calculate Mikktspace, Material Creation Mode = None.
Blender exports glTF's metres as FBX centimetres, so use Scale Factor 1 with "Convert Units" on (the default).
"""
import os
import sys

import bpy

argv = sys.argv[sys.argv.index("--") + 1:]
src, out_dir, name = argv[0], argv[1], argv[2]
os.makedirs(out_dir, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)

meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1:
    bpy.ops.object.join()
obj = bpy.context.view_layer.objects.active
obj.name = name
obj.data.name = name
# glTF importers parent meshes under empties with their own transforms: bake them into the mesh.
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

# Save the embedded images under predictable names, by the socket they feed.
for mat in obj.data.materials:
    if not mat or not mat.use_nodes:
        continue
    bsdf = next((n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if bsdf is None:
        continue

    def image_into(socket_name):
        sock = bsdf.inputs.get(socket_name)
        if sock is None or not sock.is_linked:
            return None
        node = sock.links[0].from_node
        seen = set()
        while node.type != 'TEX_IMAGE' and node.inputs and id(node) not in seen:
            seen.add(id(node))
            linked = [i for i in node.inputs if i.is_linked]
            if not linked:
                return None
            node = linked[0].links[0].from_node
        return node.image if node.type == 'TEX_IMAGE' else None

    for socket, suffix in (('Base Color', 'BaseColor'), ('Normal', 'Normal'), ('Roughness', 'ORM'), ('Metallic', 'ORM')):
        img = image_into(socket)
        path = os.path.join(out_dir, '%s_%s.png' % (name, suffix))
        if img is None or os.path.exists(path):
            continue
        img.filepath_raw = path
        img.file_format = 'PNG'
        img.save()
        print('saved', path, img.size[:])

obj.data.materials.clear()
bpy.ops.object.select_all(action='DESELECT')
obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out_dir, name + '.fbx'), use_selection=True, object_types={'MESH'},
                         mesh_smooth_type='OFF', use_custom_props=False, path_mode='STRIP', axis_forward='-Z',
                         axis_up='Y', apply_scale_options='FBX_SCALE_UNITS')
print('exported', name, len(obj.data.polygons), 'faces', [round(d, 3) for d in obj.dimensions])
