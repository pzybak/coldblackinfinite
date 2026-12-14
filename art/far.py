"""Simple versions of the players' bodies, from the finished models: each limb joined into one mesh with its colours in the vertices, at a few per cent of the triangles.
They cast the shadows and stand in for the real ones further off. Run after the crew models change: blender --background --python art/far.py"""
import bpy, os, re
HERE = os.path.dirname(os.path.abspath(__file__)); MODELS = os.path.join(HERE, "..", "client", "models"); SRC = open(os.path.join(HERE, "..", "client", "src", "Models.cs")).read()
KEEP = 0.035; DARK = {"rubber": "151618", "plastic": "1b1c1e"}   # these are dark in the scan, and only lightly tinted
def linear(c): return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
def tint(name):
    """The first colour in the game's own definition of a material."""
    m = re.search(r'"%s"(?: or "[a-z0-9_]+")* => [^"]*?(?:"(?:%s)"[^"]*)?"([0-9a-f]{6})"' % (name, "paint|metal|plastic|rubber|fabric|leather|steel|iron|chipped"), SRC)
    h = DARK.get(name) or (m.group(1) if m else "808080")
    if not m: print("no colour for", name)
    return [linear(int(h[i:i + 2], 16) / 255) for i in (0, 2, 4)]
for model in ("crew_suit", "crew_plain"):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=os.path.join(MODELS, model + ".glb")); total = 0
    far = bpy.data.materials.new("crew_far"); band = bpy.data.materials.new("crew_band_far")
    for o in [o for o in bpy.data.objects if o.type == "MESH"]:
        bpy.ops.object.select_all(action="DESELECT"); bpy.context.view_layer.objects.active = o; o.select_set(True); me = o.data; names = [m.name.split(".")[0] for m in me.materials]
        while me.color_attributes: me.color_attributes.remove(me.color_attributes[0])
        while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
        ca = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER"); cols = [tint(n) for n in names]
        for p in me.polygons:
            for li in p.loop_indices: ca.data[li].color = (*cols[p.material_index], 1)
        which = [1 if n == "crew_band" else 0 for n in names]; idx = [which[p.material_index] for p in me.polygons]; me.materials.clear(); me.materials.append(far); me.materials.append(band)
        for p, i in zip(me.polygons, idx): p.material_index = i
        if me.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.remove_doubles(threshold=.0015); bpy.ops.object.mode_set(mode="OBJECT")
        d = o.modifiers.new("d", "DECIMATE"); d.ratio = KEEP; bpy.ops.object.modifier_apply(modifier="d"); bpy.ops.object.shade_smooth(); o.data.calc_loop_triangles(); total += len(o.data.loop_triangles); me.color_attributes.active_color = me.color_attributes[0]
    out = os.path.join(MODELS, model + "_far.glb"); bpy.ops.export_scene.gltf(filepath=out, export_format="GLB", export_vertex_color="NAME", export_vertex_color_name="Col", export_all_vertex_colors=False, export_yup=True); print(model, "far:", total, "triangles,", os.path.getsize(out) // 1024, "KB")
