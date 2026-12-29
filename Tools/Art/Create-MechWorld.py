"""Build the original TurnZero industrial environment kit with local Blender."""

import json
import math
from pathlib import Path
import random
import sys

import bpy
from mathutils import Vector
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
import MechWorldDetail as detail


ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "TurnZero/Assets/ProjectFiles/Art/MechWorld"
SOURCE = ROOT / "Tools/Art/Sources/MechWorld"
RNG = random.Random(73191)
MATERIALS = {}
PARTS = []
MODELS = []
SURFACES = {
    "Armor": ((0.20, 0.26, 0.29), 0.74, 0.42, "metal"),
    "Steel": ((0.40, 0.45, 0.46), 0.94, 0.28, "metal"),
    "DarkSteel": ((0.075, 0.095, 0.105), 0.80, 0.52, "metal"),
    "Paint": ((0.55, 0.28, 0.10), 0.40, 0.48, "paint"),
    "Concrete": ((0.38, 0.36, 0.32), 0.0, 0.84, "stone"),
    "Asphalt": ((0.15, 0.17, 0.18), 0.0, 0.91, "stone"),
    "Sand": ((0.57, 0.39, 0.21), 0.0, 0.91, "sand"),
    "Rock": ((0.32, 0.26, 0.20), 0.0, 0.90, "stone"),
    "Mud": ((0.18, 0.21, 0.14), 0.0, 0.61, "stone"),
    "MossRock": ((0.22, 0.27, 0.20), 0.0, 0.88, "stone"),
    "Bark": ((0.18, 0.13, 0.075), 0.0, 0.89, "stone"),
    "Leaf": ((0.13, 0.25, 0.10), 0.0, 0.75, "leaf"),
    "Cyan": ((0.12, 0.55, 0.66), 0.45, 0.24, "signal"),
    "Amber": ((0.76, 0.36, 0.07), 0.4, 0.30, "signal"),
}


def image_file(name, pixels, non_color=False):
    image = bpy.data.images.new(name, width=pixels.shape[1], height=pixels.shape[0], alpha=True)
    if non_color:
        image.colorspace_settings.name = "Non-Color"
    image.pixels.foreach_set(pixels.astype(np.float32).ravel())
    image.filepath_raw = str(ART / "Textures" / (name + ".png"))
    image.file_format = "PNG"
    image.save()
    return image


def make_materials():
    noise = np.random.default_rng(4172)
    size = 512
    y, x = np.mgrid[0:size, 0:size] / size
    for name, (color, metallic, roughness, kind) in SURFACES.items():
        grain = noise.random((size, size)) - 0.5
        broad = np.zeros((size, size))
        for frequency, amplitude in ((4, 0.08), (16, 0.035), (64, 0.012)):
            lattice = noise.random((frequency, frequency)) - 0.5
            u, v = x * frequency, y * frequency
            ix, iy = u.astype(int), v.astype(int)
            fx, fy = u - ix, v - iy
            fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
            row0 = lattice[iy, ix] * (1 - fx) + lattice[iy, (ix + 1) % frequency] * fx
            row1 = lattice[(iy + 1) % frequency, ix] * (1 - fx) + lattice[(iy + 1) % frequency, (ix + 1) % frequency] * fx
            broad += (row0 * (1 - fy) + row1 * fy) * amplitude
        detail = broad * (3 if kind in ("stone", "sand") else 0.6) + grain * 0.025
        scratches = np.zeros((size, size))
        for stroke in range(28):
            sx, sy = noise.integers(0, size, 2)
            length = int(noise.integers(4, 40))
            scratches[sy, sx:min(size, sx + length)] = noise.uniform(0.2, 1)
        if kind in ("metal", "paint"):
            detail += scratches * 0.16
        albedo = np.ones((size, size, 4))
        albedo[:, :, :3] = np.clip(np.array(color)[None, None, :] * (1 + detail[:, :, None]), 0, 1)
        packed = np.ones_like(albedo)
        packed[:, :, 0] = np.clip(metallic + scratches * 0.12, 0, 1)
        packed[:, :, 1] = np.clip(0.94 + broad, 0, 1)
        packed[:, :, 2] = 0
        packed[:, :, 3] = np.clip(1 - roughness - grain * 0.04 - broad, 0.05, 0.9)
        height = grain * (0.003 if kind in ("metal", "paint", "signal") else 0.018) + broad
        dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * 1.6
        dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * 1.6
        normal = np.ones_like(albedo)
        normal[:, :, 0] = 0.5 - dx
        normal[:, :, 1] = 0.5 - dy
        normal[:, :, 2] = 1
        base_image = image_file(name + "Albedo", albedo)
        image_file(name + "Surface", packed, True)
        image_file(name + "Normal", normal, True)
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*color, 1)
        shader = material.node_tree.nodes.get("Principled BSDF")
        shader.inputs["Base Color"].default_value = (*color, 1)
        shader.inputs["Metallic"].default_value = metallic
        shader.inputs["Roughness"].default_value = roughness
        tex = material.node_tree.nodes.new("ShaderNodeTexImage")
        tex.image = base_image
        material.node_tree.links.new(tex.outputs["Color"], shader.inputs["Base Color"])
        if kind == "signal":
            shader.inputs["Emission Color"].default_value = (*color, 1)
            shader.inputs["Emission Strength"].default_value = 2.5
        MATERIALS[name] = material


def finish(obj, name, material, bevel=0):
    obj.name = name
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        modifier = obj.modifiers.new("Machined edges", "BEVEL")
        modifier.width = bevel
        modifier.segments = 4
        bpy.ops.object.modifier_apply(modifier=modifier.name)
        for polygon in obj.data.polygons:
            polygon.use_smooth = True
        normals = obj.modifiers.new("Machined face normals", "WEIGHTED_NORMAL")
        normals.keep_sharp = True
        bpy.ops.object.modifier_apply(modifier=normals.name)
    elif name in ("Bent pipe", "Continuous induction ring"):
        for polygon in obj.data.polygons:
            polygon.use_smooth = True
    obj.data.materials.append(MATERIALS[material])
    PARTS.append(obj)
    return obj


def box(name, p, dimensions, mat="Armor", bevel=0.035, rotation=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=p)
    obj = bpy.context.object
    obj.scale = dimensions
    if rotation:
        obj.rotation_euler = rotation
    return finish(obj, name, mat, min(bevel, min(dimensions) * 0.22))


def cylinder(name, p, radius, depth, mat="Steel", vertices=48, rotation=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=p)
    obj = bpy.context.object
    if rotation:
        obj.rotation_euler = rotation
    return finish(obj, name, mat, min(0.018, depth * 0.15))


def beam(name, a, b, radius=0.07, mat="Steel", vertices=10):
    a, b = Vector(a), Vector(b)
    obj = cylinder(name, (a + b) * 0.5, radius, (b - a).length, mat, vertices)
    obj.rotation_euler = (b - a).to_track_quat("Z", "Y").to_euler()
    return obj


def rock(name, p, scale, mat="Rock", seed=0):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=1, location=p)
    obj = bpy.context.object
    local_rng = random.Random(seed)
    for vertex in obj.data.vertices:
        vertex.co *= 0.86 + local_rng.random() * 0.24
    obj.scale = scale
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return finish(obj, name, mat)


def panel_front(p, width, height, mat="Armor", depth=0.08):
    x, y, z = p
    box("Recess", p, (width, depth, height), "DarkSteel", 0.015)
    box("Inset armor", (x, y - depth * 0.65, z), (width * 0.88, depth * 0.35, height * 0.86), mat, 0.025)
    for side in (-1, 1):
        for end in (-1, 1):
            cylinder("Captive fastener", (x + side * width * 0.36, y - depth * 0.9, z + end * height * 0.32),
                     0.027, 0.024, "Steel", 8, (math.pi / 2, 0, 0))
    for side in (-1, 1):
        cylinder("Fastener", (x + side * width * 0.38, y - depth, z + height * 0.32),
                 0.032, 0.024, "Steel", 8, (math.pi / 2, 0, 0))


def vents(p, width, height, count=6):
    x, y, z = p
    box("Vent recess", p, (width, 0.055, height), "DarkSteel", 0.015)
    for index in range(count):
        box("Cooling slat", (x, y - 0.035, z - height * 0.4 + height * 0.8 * index / max(1, count - 1)),
            (width * 0.88, 0.035, height / (count * 2.8)), "Steel", 0.007)


def export_model(name, category):
    global PARTS
    assert PARTS, name
    bpy.ops.object.select_all(action="DESELECT")
    groups = {}
    for obj in PARTS:
        groups.setdefault(obj.data.materials[0].name, []).append(obj)
    joined = []
    for material_name, objects in groups.items():
        bpy.ops.object.select_all(action="DESELECT")
        for obj in objects:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = objects[0]
        if len(objects) > 1:
            bpy.ops.object.join()
        obj = bpy.context.object
        obj.name = name + "_" + material_name
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        if not material_name.startswith("Salvaged"):
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_all(action="SELECT")
            bpy.ops.uv.cube_project(cube_size=1, correct_aspect=False)
            bpy.ops.object.mode_set(mode="OBJECT")
        obj.data.calc_loop_triangles()
        joined.append(obj)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in joined:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = joined[0]
    path = ART / "Models" / (name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"MESH"},
                            apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                            bake_anim=False, add_leaf_bones=False, path_mode="AUTO")
    vertices = [obj.matrix_world @ vertex.co for obj in joined for vertex in obj.data.vertices]
    dimensions = [max(p[axis] for p in vertices) - min(p[axis] for p in vertices) for axis in range(3)]
    triangles = sum(len(obj.data.loop_triangles) for obj in joined)
    assert triangles > 0 and all(value > 0 for value in dimensions), name
    if category == "Cell":
        assert dimensions[0] <= 3.05 and dimensions[1] <= 3.05, (name, dimensions)
    MODELS.append({"Name": name, "Category": category, "Triangles": triangles,
                   "Materials": list(groups), "BlenderDimensions": dimensions})
    index = len(MODELS) - 1
    for obj in joined:
        obj.location += Vector(((index % 8) * 18, (index // 8) * 18, 0))
    PARTS = []
    print("MECHWORLD", name, triangles, flush=True)


def floor(theme, alternate=False):
    mat = {"Urban": "Asphalt", "Station": "Armor", "Desert": "Sand", "Jungle": "Mud"}[theme]
    natural = theme in ("Desert", "Jungle")
    box("Foundation", (0, 0, -0.15), (3 if natural else 2.99, 3 if natural else 2.99, 0.3), mat, 0 if natural else 0.025)
    if theme == "Station":
        for x in (-1.12, 1.12):
            box("Deck rib", (x, 0, -0.012), (0.12, 2.82, 0.025), mat, 0.006)
        for y in (-1.15, 1.15):
            box("Deck seam", (0, y, -0.012), (2.20, 0.055, 0.025), mat, 0.004)
        if alternate:
            for index in range(11):
                box("Vent grating", (0, -0.80 + index * 0.16, -0.009), (1.7, 0.05, 0.018), mat, 0.004)
    elif theme == "Urban":
        if alternate:
            for index in range(10):
                box("Drain slots", (1.14, -0.7 + index * 0.15, -0.01), (0.22, 0.045, 0.02), mat, 0.002)
        else:
            for y in (-1.4, 1.4):
                box("Road joint", (0, y, -0.01), (2.8, 0.035, 0.02), mat, 0.002)
    export_model(theme + ("FloorB" if alternate else "Floor"), "Cell")
















def city_block():
    box("Foundation", (0, 0, 0.3), (9, 8, 0.6), "Concrete", 0.12)
    box("Habitat tower", (0, 0, 5.1), (7.2, 6.5, 9.7), "Concrete", 0.16)
    for z in (2, 5.1, 8.2, 10.05):
        box("Steel floor collar", (0, 0, z), (7.8, 7.0, 0.30), "DarkSteel")
    for x in (-3.45, 3.45):
        box("Exterior pier", (x, 0, 5.3), (0.32, 7.1, 10.1), "Armor")
    for level in range(3):
        for index in range(5):
            x = -2.7 + index * 1.35
            z = 2.9 + level * 3.05
            box("Window recess", (x, -3.32, z), (1.0, 0.11, 1.3), "DarkSteel")
            box("Glazing", (x, -3.4, z), (0.79, 0.035, 0.92), "Cyan" if (index + level) % 4 == 0 else "Armor", 0.01)
    box("Rooftop machinery", (0, 0.5, 10.6), (3.5, 3.2, 0.95), "Armor", 0.10)
    vents((0, -1.15, 10.6), 2.8, 0.6)
    export_model("HabitatBlock", "Backdrop")


def gantry(station=False):
    for x in (-4.1, 4.1):
        box("Gantry pier", (x, 0, 3.0), (1.1, 2.0, 6.0), "Armor", 0.09)
        box("Gantry shoe", (x, 0, 0.3), (2.0, 2.8, 0.6), "DarkSteel")
        for z in (1.5, 3, 4.5):
            panel_front((x, -1.04, z), 0.7, 1.0, "Paint")
    box("Gantry bridge", (0, 0, 6.2), (9.5, 2.3, 1.0), "Armor", 0.12)
    for x in range(-3, 4):
        beam("Truss", (x - 0.5, -1.18, 5.95), (x + 0.5, -1.18, 6.5), 0.06, "Steel")
    box("Safety rail", (0, -1.3, 6.95), (9.4, 0.09, 0.09), "Paint")
    if station:
        box("Dock bulkhead", (0, 1.5, 2.6), (7.2, 0.65, 5.2), "DarkSteel", 0.1)
        for x in (-2.4, 0, 2.4):
            panel_front((x, 1.12, 2.7), 2.1, 4.4)
    export_model("StationDock" if station else "ServiceGantry", "Backdrop")


def mesa(jungle=False):
    mat = "MossRock" if jungle else "Rock"
    for index in range(5):
        x = (index - 2) * 2.1
        height = 4.0 + RNG.random() * 3.8
        local_rng = random.Random(index + 120)
        rings = []
        count = 11
        for level, radius in ((0, 1.12), (0.15, 1.05), (0.60, 1.0), (0.82, 0.85), (1.0, 0.80)):
            for vertex in range(count):
                angle = vertex * math.tau / count
                radial = radius * (0.88 + local_rng.random() * 0.20)
                rings.append((x + math.cos(angle) * 2.5 * radial, math.sin(angle) * 2.8 * radial,
                              level * height + (local_rng.random() - 0.5) * 0.13))
        faces = []
        for level in range(4):
            for vertex in range(count):
                faces.append((level * count + vertex, level * count + (vertex + 1) % count,
                              (level + 1) * count + (vertex + 1) % count, (level + 1) * count + vertex))
        faces.append(tuple(range(4 * count, 5 * count)))
        mesh = bpy.data.meshes.new("Stratified cliff")
        mesh.from_pydata(rings, [], faces)
        mesh.update()
        obj = bpy.data.objects.new("Cliff buttress", mesh)
        bpy.context.collection.objects.link(obj)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        finish(obj, "Stratified cliff", mat)
    if jungle:
        for index in range(7):
            x = -4.4 + index * 1.4
            beam("Trailing root", (x, -2.2, 5.1), (x + 0.4, -2.5, 0.2), 0.11, "Bark")
    export_model("JungleEscarpment" if jungle else "DesertMesa", "Backdrop")


def palm():
    for index in range(9):
        z = index * 0.72
        a = (math.sin(index * 0.12) * 0.65, 0, z)
        b = (math.sin((index + 1) * 0.12) * 0.65, 0, z + 0.8)
        beam("Palm trunk", a, b, 0.23 - index * 0.009, "Bark", 12)
    crown = Vector((0.57, 0, 6.8))
    for index in range(10):
        angle = index * math.tau / 10
        direction = Vector((math.cos(angle), math.sin(angle), 0))
        side = Vector((-math.sin(angle), math.cos(angle), 0))
        vertices = []
        for step in range(7):
            t = step / 6
            center = crown + direction * (t * 3.2) + Vector((0, 0, math.sin(t * math.pi) * 0.6 - t * 0.7))
            width = math.sin(t * math.pi) * 0.55 + 0.015
            vertices.extend([center - side * width, center + side * width])
        faces = [(step * 2, step * 2 + 1, step * 2 + 3, step * 2 + 2) for step in range(6)]
        faces += [tuple(reversed(face)) for face in faces]
        mesh = bpy.data.meshes.new("Palm frond")
        mesh.from_pydata(vertices, [], faces)
        mesh.update()
        obj = bpy.data.objects.new("Frond", mesh)
        bpy.context.collection.objects.link(obj)
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        finish(obj, "Palm leaf", "Leaf")
        beam("Frond rib", crown, crown + direction * 2.5, 0.035, "Leaf", 6)
    export_model("CanopyPalm", "Backdrop")


def container():
    box("Cargo shell", (0, 0, 1.25), (2.65, 5.6, 2.5), "Armor", 0.10)
    for y in np.linspace(-2.6, 2.6, 9):
        box("Cargo rib", (0, float(y), 1.25), (2.77, 0.13, 2.6), "DarkSteel", 0.018)
    for x in (-0.65, 0.65):
        panel_front((x, -2.85, 1.3), 1.12, 2.0, "Paint")
        beam("Door lock", (x, -2.96, 0.35), (x, -2.96, 2.2), 0.045)
    export_model("CargoContainer", "Backdrop")


def main():
    if "--urban-industrial" in sys.argv:
        import MechWorldIndustrial
        MechWorldIndustrial.rebuild(sys.modules[__name__], detail)
        return

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.context.scene.unit_settings.system = "METRIC"
    for folder in (ART / "Models", ART / "Textures", SOURCE):
        folder.mkdir(parents=True, exist_ok=True)
    make_materials()
    detail.configure(sys.modules[__name__])
    for theme in ("Urban", "Station", "Desert", "Jungle"):
        for alternate in (False, True):
            floor(theme, alternate)
            detail.terrain(theme, False, alternate)
            detail.terrain(theme, True, alternate)
    detail.props()
    city_block()
    gantry()
    gantry(True)
    mesa()
    mesa(True)
    palm()
    container()
    detail.connected()
    for image in bpy.data.images:
        if image.filepath:
            image.filepath = bpy.path.relpath(bpy.path.abspath(image.filepath), start=str(SOURCE))
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "MechWorld.blend"))
    manifest = {
        "Generator": "Tools/Art/Create-MechWorld.py",
        "BlenderVersion": bpy.app.version_string,
        "Seed": 73191,
        "TileSpacing": 3.0,
        "Materials": [{"Name": name, "Color": list(values[0]), "Metallic": values[1],
                       "Smoothness": 1 - values[2], "Emissive": values[3] == "signal"}
                      for name, values in SURFACES.items()],
        "Models": MODELS,
        "Reuse": detail.usage_report(),
    }
    (ART / "Manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    (SOURCE / "AssetSource.json").write_text(json.dumps({
        "AssetId": "MechWorld", "SourceType": "Owned asset kitbash plus original Blender geometry and procedural surfaces",
        "Generator": manifest["Generator"], "BlenderVersion": bpy.app.version_string,
        "Seed": 73191, "ExternalGenerationServices": [], "SourceFile": "MechWorld.blend",
        "GameFiles": "TurnZero/Assets/ProjectFiles/Art/MechWorld",
        "Target": "PC; 3-metre grid cells; original Mech Constructor character assets remain separate",
        "Export": "FBX mesh only; metres; forward -Z, up Y; no animation or embedded textures",
        "Textures": "14 shared 512px sets; Albedo sRGB, Normal linear, Surface linear R=metallic G=occlusion A=smoothness",
        "Rebuild": "blender --background --factory-startup --python-exit-code 1 --python Tools/Art/Create-MechWorld.py",
        "UnityMenu": "TurnZero/Mech World/Build all environments and props",
        "Reuse": detail.usage_report(),
        "UnityReuse": {
            "BackdropPrefabs": ["SM_MERGED_BP_Building9", "SM_House_Shop_A_Front", "SM_Vent_Round_F", "SM_Pipe_Wall_Side_A"],
            "BackdropSource": "Assets/External/HIVEMIND/CyberpunkCity/HDRP(Default)/Art/Prefabs/",
            "BackdropPlacements": 18,
            "SurfaceNormals": ["M_Steel_03", "M_Concrete_02"],
            "Policy": "Static highest-detail LOD for Blender extraction; original character rigs untouched; background colliders, scripts, lights and reflection probes removed or disabled"
        },
        "Notes": "Contains derivatives of the project's owned Mech Constructor and Polygon Sci-Fi City assets. Original UVs and existing mech PBR maps are retained. Do not redistribute source parts as a standalone asset pack.",
    }, indent=2) + "\n", encoding="utf-8")
    assert len(MODELS) == 72, len(MODELS)
    print("MECHWORLD COMPLETE", len(MODELS), "models", sum(m["Triangles"] for m in MODELS), "triangles", flush=True)


if __name__ == "__main__":
    main()
