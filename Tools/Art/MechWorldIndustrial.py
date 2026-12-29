"""Rounded industrial assemblies; the grid clips visibility pieces, never the design."""
import json
import math
import bpy
from mathutils import Vector


def head(d, name, center, scale, material):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=24, radius=1, location=center)
    obj = bpy.context.object
    obj.scale = scale
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return d.G.finish(obj, name, material)


def band(d, center, direction, radius, material="Steel", thickness=0.045):
    bpy.ops.mesh.primitive_torus_add(major_segments=64, minor_segments=10, major_radius=radius,
                                  minor_radius=thickness, location=center)
    obj = bpy.context.object
    obj.rotation_euler = Vector(direction).to_track_quat("Z", "Y").to_euler()
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    d.G.finish(obj, "Machined flange ring", material)


def vessel(d, a, b, radius, material="Armor"):
    a, b = Vector(a), Vector(b)
    direction = (b - a).normalized()
    d.G.beam("Continuous pressure shell", a, b, radius, material, 64)
    for point in (a, b):
        head(d, "Dished pressure head", point, (radius, radius, radius), material)
        band(d, point, direction, radius * 1.005)
        across = direction.cross(Vector((0, 0, 1)))
        if across.length < 0.001:
            across = Vector((1, 0, 0))
        across.normalize()
        upright = direction.cross(across).normalized()
        for index in range(8):
            angle = index * math.tau / 8
            bolt = point + (across * math.cos(angle) + upright * math.sin(angle)) * radius * 1.07
            d.G.beam("Flange stud", bolt - direction * 0.05, bolt + direction * 0.05, 0.035, "DarkSteel", 12)
    for fraction in (0.22, 0.70):
        band(d, a.lerp(b, fraction), direction, radius * 1.015, "DarkSteel", 0.065)


def feet(d, x, y, extent=0.85):
    for side in (-1, 1):
        for end in (-1, 1):
            point = (x + side * extent, y + end * 0.67, 0.08)
            d.G.cylinder("Independent vibration foot", point, 0.16, 0.14, "DarkSteel", 32)
            d.G.cylinder("Hold-down bolt", (point[0], point[1], 0.18), 0.048, 0.09, "Steel", 12)


def vertical_unit(d, x, y, tall, variant=0):
    if tall:
        radius = 0.63 if variant % 2 == 0 else 0.72
        vessel(d, (x - 0.10, y + 0.12, 0.90), (x - 0.10, y + 0.12, 1.65), radius)
        d.owned("IndustrialUnit", (x + 0.35, y - 0.72, 1.16), (1.35, 0.68, 1.75),
                (0, 0, 0.08 if variant % 2 else -0.10), "Steel")
        d.owned("Fuel", (x - 0.84, y + 0.15, 0.72), (0.62, 1.2, 1.35), (0.04, 0, 0.1))
        d.owned("Frame", (x - 0.1, y + 0.1, 2.12), (1.65, 1.50, 0.68), (math.pi / 2, 0, 0.08))
        d.owned("Motor", (x + 0.30, y + 0.72, 1.20), (1.40, 0.72, 1.25), (math.pi / 2, 0, 0.08))
        d.pipe([(x + 0.60, y + 0.12, 0.2), (x + 0.94, y + 0.2, 1.5),
                (x + 0.55, y + 0.15, 2.55), (x - 0.05, y + 0.15, 2.30)], 0.085, "Paint")
        d.G.cylinder("Top isolation valve", (x - 0.1, y + 0.12, 2.43), 0.12, 0.25, "DarkSteel", 32)
        band(d, (x - 0.1, y + 0.12, 2.59), (0, 0, 1), 0.19, "Paint", 0.025)
        for index in range(6):
            angle = index * math.tau / 6
            d.G.beam("Valve wheel spoke", (x - 0.1, y + 0.12, 2.59),
                     (x - 0.1 + math.cos(angle) * 0.18, y + 0.12 + math.sin(angle) * 0.18, 2.59), 0.018, "Paint", 12)
    else:
        vessel(d, (x - 0.70, y - 0.18, 0.46), (x + 0.62, y + 0.14, 0.46), 0.36, "DarkSteel")
        d.owned("Motor", (x + 0.47, y - 0.56, 0.52), (1.15, 0.85, 0.80), (math.pi / 2, 0, -0.12))
        d.pipe([(x - 1.10, y + 0.45, 0.22), (x - 0.5, y + 0.69, 0.70),
                (x + 0.45, y + 0.64, 0.58), (x + 1.10, y + 0.3, 0.22)], 0.065, "Steel")
    feet(d, x, y)


def terrain(d, wall=False, alternate=False, shape=None):
    cells = d.SHAPES[shape] if shape else [(0, 0)]
    if len(cells) == 1:
        vertical_unit(d, 0, 0, wall, int(alternate))
    else:
        row = [cell for cell in cells if cell[1] == 0]
        left = min(cell[0] for cell in row) * 3
        right = max(cell[0] for cell in row) * 3
        radius = 0.77 if wall else 0.34
        z = 1.38 if wall else 0.46
        vessel(d, (left - 0.52, 0.12, z), (right + 0.52, 0.12, z), radius)
        for index, (cx, cy) in enumerate(cells):
            x, y = cx * 3, cy * 3
            if cy != 0:
                vertical_unit(d, x + 0.05, y, wall, index)
                d.pipe([(0, 0, z), (0.20, y * 0.45, z + 0.25), (x + 0.1, y, z)],
                       0.15 if wall else 0.09, "Steel")
            else:
                feet(d, x, y)
                if index == 0 or index == len(row) - 1:
                    d.owned("IndustrialUnit" if wall else "Motor", (x + 0.10, -0.72, z - 0.05),
                            (1.48, 0.72, 1.75 if wall else 0.65),
                            (0, 0, -0.12) if wall else (math.pi / 2, 0, 0.14), "Steel" if wall else None)
                    if wall:
                        d.owned("Motor", (x - 0.12, 0.78, z), (1.65, 0.73, 1.30), (math.pi / 2, 0, -0.10))
                        d.owned("Frame", (x, 0.05, z + radius - 0.05), (1.75, 1.65, 0.75), (math.pi / 2, 0, 0.04))
            d.pipe([(x - 0.97, y + 0.77, 0.22), (x - 0.85, y + 0.88, z + 0.20),
                    (x + 0.65, y + 0.85, z + 0.34), (x + 1.02, y + 0.67, 0.3)], 0.065, "Paint")
        # A complete header runs across several cells without cell-sized end caps or plinths.
        d.pipe([(left - 0.9, -0.46, 0.22), (left - 0.65, -0.48, z + radius + 0.13),
                (right + 0.75, -0.42, z + radius + 0.18), (right + 0.95, -0.4, 0.26)], 0.095, "Steel")
    name = "Urban" + ("Wall" if wall else "Cover") + (shape if shape else "B" if alternate else "")
    d.export(name, "Connected terrain" if shape else "Cell", cells if shape else None)


def command_foundry(d):
    vessel(d, (-0.57, 0.32, 0.94), (-0.57, 0.32, 1.67), 0.62)
    d.owned("IndustrialUnit", (-0.45, 0.89, 1.0), (1.35, 0.65, 1.70), (0, 0, 0.04), "Steel")
    d.owned("Motor", (-0.5, -0.67, 0.62), (1.1, 0.9, 1.0), (math.pi / 2, 0, -0.1))
    d.owned("Cockpit", (0.69, -0.20, 1.64), (1.0, 1.1, 0.85), (0, 0, -0.07))
    d.owned("Frame", (0.24, 0.1, 0.31), (2.4, 2.35, 0.55), (math.pi / 2, 0, 0))
    for side in (-1, 1):
        d.G.beam("Open service gantry", (1.02, side * 0.90, 0.16), (1.02, side * 0.86, 2.30), 0.095, "DarkSteel", 32)
        d.pipe([(1.02, side * 0.86, 2.3), (0.6, side * 0.88, 2.65),
                (-0.35, side * 0.88, 2.55)], 0.10, "Steel")
        d.G.box("Loading rail", (0.60 + side * 0.30, -0.24, 0.15), (0.11, 2.05, 0.14), "Steel", 0.04)
    d.pipe([(-1.1, -0.63, 0.18), (-1.18, 0.4, 0.70), (-0.96, 0.42, 2.42),
            (-0.3, 0.4, 2.64), (0.67, 0.42, 1.68)], 0.075, "Paint")
    d.owned("Antenna", (0.67, 0.66, 2.65), (0.40, 0.45, 0.80))
    feet(d, 0, 0, 1.10)
    d.export("CommandFoundry", "Prop")


def rebuild(generator, detail):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    for name, (color, metallic, roughness, kind) in generator.SURFACES.items():
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*color, 1)
        shader = material.node_tree.nodes.get("Principled BSDF")
        shader.inputs["Metallic"].default_value = metallic
        shader.inputs["Roughness"].default_value = roughness
        texture = material.node_tree.nodes.new("ShaderNodeTexImage")
        texture.image = bpy.data.images.load(str(generator.ART / "Textures" / (name + "Albedo.png")))
        material.node_tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])
        generator.MATERIALS[name] = material
    detail.configure(generator)
    for alternate in (False, True):
        detail.terrain("Urban", False, alternate)
        detail.terrain("Urban", True, alternate)
    for shape in detail.SHAPES:
        detail.terrain("Urban", False, shape=shape)
        detail.terrain("Urban", True, shape=shape)
    detail.props()
    for image in bpy.data.images:
        if image.filepath:
            image.filepath = bpy.path.relpath(bpy.path.abspath(image.filepath), start=str(generator.SOURCE))
    path = generator.SOURCE / "UrbanIndustrial.blend"
    bpy.ops.wm.save_as_mainfile(filepath=str(path), compress=True)
    manifest_path = generator.ART / "Manifest.json"
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    replacement = {model["Name"]: model for model in generator.MODELS}
    manifest["Models"] = [replacement.get(model["Name"], model) for model in manifest["Models"]]
    generator.MODELS[:] = manifest["Models"]
    manifest["Reuse"] = detail.usage_report()
    manifest["IndustrialRevision"] = {"Source": "Tools/Art/Sources/MechWorld/UrbanIndustrial.blend",
        "Generator": "blender --background --factory-startup --python-exit-code 1 --python Tools/Art/Create-MechWorld.py -- --urban-industrial",
        "RebuiltModels": sorted(replacement), "Method": "Rounded pressure vessels, dished heads, continuous headers, open gantries and existing detailed machinery; original PBR textures reused"}
    manifest_path.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    (generator.SOURCE / "UrbanIndustrialSource.json").write_text(json.dumps(manifest["IndustrialRevision"], indent=2) + "\n", encoding="utf-8")
    print("URBAN INDUSTRIAL COMPLETE", len(replacement), "source models", flush=True)
