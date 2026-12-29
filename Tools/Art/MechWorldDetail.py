"""Owned-part kitbashing and connected, cell-clipped industrial scenery."""
import json
import math
import random
import re
import sys
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector, Euler

G = None
PARTS = {}
USES = []
SHAPES = {"Domino": [(0, 0), (1, 0)], "L3": [(0, 0), (1, 0), (0, 1)],
          "Plus5": [(0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)]}


def configure(generator):
    global G, PARTS
    G = generator
    path = G.SOURCE / "OwnedParts.json"
    assert path.exists(), "Export owned parts from Unity before generating this revision."
    PARTS = {part["Name"]: part for part in json.loads(path.read_text(encoding="utf-8-sig"))["Parts"]}
    for family, material_name in (("LtMed", "SalvagedLight"), ("Spiders", "SalvagedSpider")):
        folder = G.ROOT / "TurnZero/Assets/External" / ("Mech_Constructor_" + family) / "Materials"
        mat = bpy.data.materials.new(material_name)
        shader = mat.node_tree.nodes.get("Principled BSDF")
        shader.inputs["Metallic"].default_value = 0.8
        shader.inputs["Roughness"].default_value = 0.3
        image = bpy.data.images.load(str(folder / ("MC_LtMed_Diffuse_White.png" if family == "LtMed" else "MC_Spiders_Diffuse_White.png")))
        tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
        tex.image = image
        mat.node_tree.links.new(tex.outputs["Color"], shader.inputs["Base Color"])
        G.MATERIALS[material_name] = mat


def owned(name, position, size, rotation=(0, 0, 0), material=None):
    part = PARTS[name]
    points = [Vector(piece["Positions"][index:index + 3]) for piece in part["Meshes"]
              for index in range(0, len(piece["Positions"]), 3)]
    low = Vector(tuple(min(v[axis] for v in points) for axis in range(3)))
    high = Vector(tuple(max(v[axis] for v in points) for axis in range(3)))
    center = (low + high) / 2
    matrix = Euler(rotation).to_matrix()
    rotated = [matrix @ (point - center) for point in points]
    extent = [max(point[axis] for point in rotated) - min(point[axis] for point in rotated) for axis in range(3)]
    scale = min(size[axis] / max(0.001, extent[axis]) for axis in range(3))
    triangles = 0
    for piece in part["Meshes"]:
        vertices = [(matrix @ (Vector(piece["Positions"][index:index + 3]) - center)) * scale
                    for index in range(0, len(piece["Positions"]), 3)]
        faces = [piece["Triangles"][index:index + 3] for index in range(0, len(piece["Triangles"]), 3)]
        mesh = bpy.data.meshes.new(name + " retained UV geometry")
        mesh.from_pydata(vertices, [], faces)
        mesh.update()
        uv = mesh.uv_layers.new(name="Original atlas UV")
        for polygon in mesh.polygons:
            polygon.use_smooth = True
            for loop_index in polygon.loop_indices:
                vertex = mesh.loops[loop_index].vertex_index
                uv.data[loop_index].uv = piece["UV"][vertex * 2:vertex * 2 + 2]
        normals = [matrix @ Vector(piece["Normals"][index:index + 3]) for index in range(0, len(piece["Normals"]), 3)]
        mesh.normals_split_custom_set_from_vertices(normals)
        obj = bpy.data.objects.new("Owned " + name, mesh)
        bpy.context.collection.objects.link(obj)
        obj.location = position
        obj.data.materials.append(G.MATERIALS[material or part["Material"]])
        G.PARTS.append(obj)
        triangles += len(faces)
    USES.append({"Part": name, "Source": part["Source"], "InputTriangles": triangles})


def pipe(points, radius=0.06, material="Steel"):
    curve = bpy.data.curves.new("Bent service conduit", "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = radius
    curve.bevel_resolution = 4
    spline = curve.splines.new("BEZIER")
    spline.bezier_points.add(len(points) - 1)
    for index, (point, location) in enumerate(zip(spline.bezier_points, points)):
        point.co = location
        previous = Vector(points[max(0, index - 1)])
        following = Vector(points[min(len(points) - 1, index + 1)])
        lengths = [(Vector(location) - previous).length, (following - Vector(location)).length]
        length = min(value for value in lengths if value > 0.0001) * 0.28
        tangent = (following - previous).normalized() * length
        point.handle_left_type = "FREE"
        point.handle_right_type = "FREE"
        point.handle_left = point.co - tangent
        point.handle_right = point.co + tangent
    obj = bpy.data.objects.new("Routed conduit", curve)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.convert(target="MESH")
    G.finish(bpy.context.object, "Bent pipe", material)


def hull(cells, height, material="Armor", base=0.08, bevel=0.09):
    occupied = set(cells)
    vertices = []
    faces = []
    lookup = {}

    def vertex(x, y, z):
        key = (x, y, z)
        if key not in lookup:
            lookup[key] = len(vertices)
            vertices.append(key)
        return lookup[key]

    for cx, cy in cells:
        corners = [(cx * 3 - 1.48, cy * 3 - 1.48), (cx * 3 + 1.48, cy * 3 - 1.48),
                   (cx * 3 + 1.48, cy * 3 + 1.48), (cx * 3 - 1.48, cy * 3 + 1.48)]
        # Exact shared boundaries join the footprint into a single continuous shell.
        corners = [(round((x + 1.48) / 3) * 3 - 1.5, round((y + 1.48) / 3) * 3 - 1.5) for x, y in corners]
        bottom = [vertex(x, y, base) for x, y in corners]
        top = [vertex(x, y, height) for x, y in corners]
        faces += [top, list(reversed(bottom))]
        for edge, neighbor in enumerate(((cx, cy - 1), (cx + 1, cy), (cx, cy + 1), (cx - 1, cy))):
            if neighbor not in occupied:
                next_edge = (edge + 1) % 4
                faces.append([bottom[edge], bottom[next_edge], top[next_edge], top[edge]])
    mesh = bpy.data.meshes.new("Connected footprint shell")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new("Continuous hull", mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    return G.finish(obj, "Connected footprint shell", material, bevel)


def ridge(cells, height, jungle=False, seed=731):
    rng = random.Random(seed)
    vertices = []
    faces = []
    indices = {}
    subdivisions = 10
    occupied = set(cells)

    def vertex(ix, iy):
        key = (ix, iy)
        if key not in indices:
            x, y = ix * 3 / subdivisions - 1.5, iy * 3 / subdivisions - 1.5
            left = (math.floor((ix - 0.01) / subdivisions), math.floor((iy + 0.01) / subdivisions)) in occupied
            right = (math.floor((ix + 0.01) / subdivisions), math.floor((iy + 0.01) / subdivisions)) in occupied
            down = (math.floor((ix + 0.01) / subdivisions), math.floor((iy - 0.01) / subdivisions)) in occupied
            up = (math.floor((ix + 0.01) / subdivisions), math.floor((iy + 0.01) / subdivisions)) in occupied
            erosion = 0.20 + 0.12 * (0.5 + 0.5 * math.sin(ix * 0.91 + iy * 0.47))
            if ix % subdivisions == 0 and left != right:
                x += erosion if right else -erosion
            if iy % subdivisions == 0 and down != up:
                y += erosion if up else -erosion
            z = height + math.sin(x * 0.67 + y * 0.31) * 0.43 + math.cos(y * 1.17 - x * 0.24) * 0.20
            z += rng.uniform(-0.055, 0.055)
            indices[key] = len(vertices)
            vertices.append((x, y, z))
        return indices[key]

    for cx, cy in cells:
        for y in range(subdivisions):
            for x in range(subdivisions):
                ix, iy = cx * subdivisions + x, cy * subdivisions + y
                faces.append([vertex(ix, iy), vertex(ix + 1, iy), vertex(ix + 1, iy + 1), vertex(ix, iy + 1)])
    edge_counts = {}
    for face in faces:
        for index in range(4):
            edge = (face[index], face[(index + 1) % 4])
            key = tuple(sorted(edge))
            count = edge_counts.get(key, (0, edge))[0]
            edge_counts[key] = (count + 1, edge)
    for count, edge in list(edge_counts.values()):
        if count != 1:
            continue
        a, b = edge
        first = len(vertices)
        pa, pb = vertices[a], vertices[b]
        # Angled sediment layers give the silhouette ledges rather than repeated boulders.
        for fraction, expansion in ((0.72, 0.96), (0.55, 1.0), (0.31, 0.93), (0, 0.98)):
            bend_a = 0.055 * math.sin(pa[0] * 1.3 + pa[1] + fraction * 8)
            bend_b = 0.055 * math.sin(pb[0] * 1.3 + pb[1] + fraction * 8)
            vertices += [(pa[0] + bend_a, pa[1] + bend_a, pa[2] * fraction),
                         (pb[0] + bend_b, pb[1] + bend_b, pb[2] * fraction)]
        previous_a, previous_b = a, b
        for step in range(4):
            na, nb = first + step * 2, first + step * 2 + 1
            faces.append([previous_b, previous_a, na, nb])
            previous_a, previous_b = na, nb
    mesh = bpy.data.meshes.new("Eroded connected escarpment")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new("One geological mass", mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    G.finish(obj, "Eroded connected ridge", "MossRock" if jungle else "Rock")
    if jungle:
        for index, (cx, cy) in enumerate(cells):
            x, y = cx * 3 + 0.5, cy * 3 - 0.68
            top = height + math.sin(x * 0.67 + y * 0.31) * 0.43 + math.cos(y * 1.17 - x * 0.24) * 0.20
            pipe([(cx * 3 - 1.0, cy * 3 - 1.0, top - 0.1), (cx * 3 - 0.82, cy * 3 - 1.16, height * 0.5),
                  (cx * 3 - 1.05, cy * 3 - 1.12, 0.1)], 0.07 + index * 0.006, "Bark")
            fern((x, y, top + 0.02), 0.45, index + seed)


def fern(position, scale, seed):
    rng = random.Random(seed)
    for index in range(6):
        angle = index * math.tau / 6 + rng.uniform(-0.25, 0.25)
        start = Vector(position)
        end = start + Vector((math.cos(angle), math.sin(angle), 0.18)) * scale
        G.beam("Fern stem", start, end, 0.013, "Leaf", 5)
        for step in range(1, 6):
            center = start.lerp(end, step / 6)
            span = scale * (1 - step / 7) * 0.27
            for side in (-1, 1):
                tip = center + Vector((-math.sin(angle) * span * side, math.cos(angle) * span * side, 0.04))
                mesh = bpy.data.meshes.new("Fern leaflet")
                mesh.from_pydata([center, tip, center + (end - start) * 0.13], [], [(0, 1, 2), (2, 1, 0)])
                mesh.update()
                obj = bpy.data.objects.new("Wild fern", mesh)
                bpy.context.collection.objects.link(obj)
                G.finish(obj, "Wild fern", "Leaf")


def export(name, category, cells=None):
    global USES
    reuse = list(USES)
    USES = []
    if category == "Cell":
        for obj in G.PARTS:
            bpy.ops.object.select_all(action="DESELECT")
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
            bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
            bm = bmesh.new()
            bm.from_mesh(obj.data)
            for axis in (0, 1):
                for sign in (-1, 1):
                    point = Vector((0, 0, 0))
                    normal = Vector((0, 0, 0))
                    point[axis], normal[axis] = sign * 1.5, sign
                    bmesh.ops.bisect_plane(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces),
                                          dist=0.000001, plane_co=point, plane_no=normal, clear_outer=True)
            bm.to_mesh(obj.data)
            bm.free()
    G.export_model(name, category)
    G.MODELS[-1]["OwnedParts"] = reuse
    if cells is None:
        return
    # Export fragments from the connected source; all seams have matching coordinates and UVs.
    full = [obj for obj in bpy.context.selected_objects if obj.type == "MESH"]
    saved_positions = {obj: obj.location.copy() for obj in full}
    index = len(G.MODELS) - 1
    offset = Vector(((index % 8) * 18, (index // 8) * 18, 0))
    for cell_index, (cx, cy) in enumerate(cells):
        chunks = []
        for original in full:
            obj = original.copy()
            obj.data = original.data.copy()
            bpy.context.collection.objects.link(obj)
            obj.location -= offset
            bm = bmesh.new()
            bm.from_mesh(obj.data)
            for axis, boundary, sign in ((0, cx * 3 - 1.5, -1), (0, cx * 3 + 1.5, 1),
                                         (1, cy * 3 - 1.5, -1), (1, cy * 3 + 1.5, 1)):
                plane = Vector((0, 0, 0))
                normal = Vector((0, 0, 0))
                plane[axis], normal[axis] = boundary, sign
                bmesh.ops.bisect_plane(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces),
                                      dist=0.000001, plane_co=plane, plane_no=normal, clear_outer=True)
            bm.to_mesh(obj.data)
            bm.free()
            if len(obj.data.polygons) == 0:
                bpy.data.objects.remove(obj, do_unlink=True)
                continue
            for vertex in obj.data.vertices:
                vertex.co -= Vector((cx * 3, cy * 3, 0))
            chunks.append(obj)
        assert chunks, (name, cell_index)
        bpy.ops.object.select_all(action="DESELECT")
        for obj in chunks:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = chunks[0]
        fragment_name = name + "Cell" + str(cell_index)
        bpy.ops.export_scene.fbx(filepath=str(G.ART / "Models" / (fragment_name + ".fbx")), use_selection=True,
                                object_types={"MESH"}, apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                                bake_anim=False, add_leaf_bones=False, path_mode="AUTO")
        for obj in chunks:
            bpy.data.objects.remove(obj, do_unlink=True)
    G.MODELS[-1]["Cells"] = cells
    G.MODELS[-1]["Fragments"] = [name + "Cell" + str(index) for index in range(len(cells))]


def terrain(theme, wall=False, alternate=False, shape=None):
    if theme == "Urban":
        import MechWorldIndustrial
        MechWorldIndustrial.terrain(sys.modules[__name__], wall, alternate, shape)
        return

    cells = SHAPES[shape] if shape else [(0, 0)]
    natural = theme in ("Desert", "Jungle")
    height = 2.65 if wall else 0.65
    if natural:
        ridge(cells, height, theme == "Jungle", 411 + int(alternate))
        if theme == "Desert":
            owned("Shield", (0.35, -0.90, 0.5), (1.4, 0.7, 1.0), (0.2, 0.35, 0.2))
    else:
        hull(cells, 0.23, "DarkSteel", 0.02)
        hull(cells, (1.35 if theme == "Urban" else 0.88) if wall else 0.36,
             "Concrete" if theme == "Urban" else "Armor", 0.24, 0.12)
        for index, (cx, cy) in enumerate(cells):
            rng = random.Random(index * 177 + 311 + int(alternate))
            x, y = cx * 3, cy * 3
            if theme == "Urban":
                owned("Rubble", (x + 0.1, y - 0.2, height - 0.08), (2.4, 2.2, 0.55), (0.07, -0.1, rng.uniform(-0.4, 0.4)), "Concrete")
                owned("Frame", (x - 0.2, y + 0.3, height + 0.25), (2.1, 1.4, 0.8), (math.pi / 2, 0.13, rng.uniform(-0.3, 0.3)))
                if wall:
                    G.box("Broken rear retaining plate", (x - 0.10, y + 0.73, 1.85), (2.45, 0.38, 2.1),
                          "Concrete", 0.12, (0.08, -0.06, rng.uniform(-0.07, 0.07)))
            else:
                owned("Motor" if index % 2 == 0 else "Fuel", (x - 0.1, y - 0.1, 1.35 if wall else 0.6),
                      (2.5, 2.1, 1.6 if wall else 0.85), (math.pi / 2, 0, rng.uniform(-0.12, 0.12)))
                if wall and index == 0:
                    owned("Power", (x - 0.2, y + 0.1, 1.3), (2.4, 1.8, 1.6), (0, 0, 0.12), "DarkSteel")
                owned("IndustrialUnit", (x + 0.15, y + 0.15, 2.13 if wall else 0.72),
                      (2.55, 1.90, 1.6 if wall else 0.85), (0, 0, rng.uniform(-0.09, 0.09)), "Steel")
            if wall:
                owned("Pipes", (x + 0.83, y + 0.42, height * 0.65), (0.85, 1.5, 1.7), (0.08, 0, 0), "Steel")
            for side in (-1, 1):
                pipe([(x + side * 1.24, y - 1.0, 0.3), (x + side * 1.1, y - 1.15, height * 0.72),
                      (x + side * 0.7, y - 1.2, height + 0.05)], 0.055, "Steel")
            if wall:
                G.box("Misaligned service armor", (x + 0.25, y - 1.36, height * 0.61), (1.65, 0.16, 1.20), "Armor", 0.06,
                      (0.04, rng.uniform(-0.14, 0.14), rng.uniform(-0.12, 0.12)))
                G.vents((x - 0.1, y - 1.47, height * 0.65), 0.82, 0.55)
            else:
                owned("Vent", (x + 0.2, y - 0.7, height + 0.12), (1.3, 0.8, 0.5), (0, 0, rng.uniform(-0.2, 0.2)), "DarkSteel")
        for cx, cy in cells[1:]:
            # One service spine crosses the internal cell boundary without modular end caps.
            middle = Vector((cx * 1.5, cy * 1.5, height + 0.2))
            pipe([(0, 0, height + 0.2), middle, (cx * 3, cy * 3, height + 0.2)], 0.11, "Paint")
    kind = "Wall" if wall else "Cover"
    name = theme + kind + (shape if shape else "B" if alternate else "")
    export(name, "Connected terrain" if shape else "Cell", cells if shape else None)


def props():
    import MechWorldIndustrial
    MechWorldIndustrial.command_foundry(sys.modules[__name__])

    G.cylinder("Recessed transfer aperture", (0, 0, 0.12), 1.1, 0.22, "DarkSteel", 48)
    bpy.ops.mesh.primitive_torus_add(major_segments=48, minor_segments=12, location=(0, 0, 0.23), major_radius=1.10, minor_radius=0.13)
    G.finish(bpy.context.object, "Continuous induction ring", "Steel")
    for index in range(6):
        angle = index * math.tau / 6
        owned("Shield" if index % 2 == 0 else "Motor", (math.cos(angle) * 1.0, math.sin(angle) * 1.0, 0.29),
              (0.65, 0.55, 0.36), (math.pi / 2, 0, angle))
        G.box("Induction segment", (math.cos(angle) * 0.85, math.sin(angle) * 0.85, 0.30), (0.22, 0.06, 0.03), "Cyan", 0.005, (0, 0, angle))
    export("TransferPad", "Prop")

    owned("Frame", (0, 0, 0.26), (1.7, 1.5, 0.6), (math.pi / 2, 0, 0))
    owned("Motor", (0, 0, 0.65), (1.0, 1.0, 1.05))
    G.beam("Radar structural mast", (0, 0, 0.3), (0.12, 0.05, 1.9), 0.16, "DarkSteel", 12)
    owned("Cockpit", (0.12, 0.05, 1.55), (0.85, 0.7, 0.72))
    owned("Antenna", (0.28, 0.1, 2.1), (1.7, 0.5, 1.3), (0, 0.10, 0))
    G.box("Phased receiver", (0, -0.22, 2.04), (1.65, 0.19, 0.48), "DarkSteel", 0.10, (0.1, 0.08, 0))
    for index in range(9):
        G.box("Receiver element", (-0.64 + index * 0.16, -0.34, 2.04), (0.085, 0.04, 0.27), "Steel", 0.015)
    pipe([(0.24, 0.2, 0.3), (0.4, 0.3, 1.1), (0.2, 0.2, 1.9)], 0.045, "Paint")
    export("SensorMast", "Prop")

    owned("Cargo", (0, 0, 0.48), (1.8, 1.2, 0.95), (math.pi / 2, 0, -0.035))
    G.box("Armored crate footing", (0, 0, 0.11), (1.73, 1.16, 0.20), "DarkSteel", 0.07)
    for x in (-0.73, 0.73):
        for y in (-0.46, 0.46):
            G.box("Impact corner", (x, y, 0.48), (0.18, 0.18, 0.80), "Steel", 0.045)
    G.box("Offset cargo lid", (-0.06, -0.03, 0.88), (1.40, 0.95, 0.13), "Armor", 0.09, (0.03, -0.04, 0.04))
    for x in (-0.54, 0.54):
        G.box("Crate quick latch", (x, -0.57, 0.59), (0.19, 0.12, 0.27), "Paint", 0.025)
    G.beam("Cargo locking rod", (-0.72, -0.57, 0.15), (0.7, -0.57, 0.72), 0.04, "Steel")
    export("SalvageCrate", "Prop")

    owned("Motor", (0, 0, 0.62), (1.7, 1.15, 1.2), (math.pi / 2, 0, math.pi / 2))
    owned("Fuel", (-0.35, 0.15, 0.57), (1.3, 0.7, 0.9), (math.pi / 2, 0, 0.2))
    owned("Frame", (0, 0, 0.14), (1.9, 1.4, 0.4), (math.pi / 2, 0, 0))
    pipe([(-0.7, -0.46, 0.36), (-0.32, -0.58, 0.92), (0.64, -0.4, 0.64)], 0.04, "Paint")
    export("ReactorModule", "Prop")


def connected():
    for theme in ("Urban", "Station", "Desert", "Jungle"):
        for shape, cells in SHAPES.items():
            material = {"Urban": "Asphalt", "Station": "Armor", "Desert": "Sand", "Jungle": "Mud"}[theme]
            hull(cells, 0, material, -0.2, 0.025)
            export(theme + "Ground" + shape, "Connected ground", cells)
            for wall in (False, True):
                terrain(theme, wall, False, shape)


def usage_report():
    used = [part for model in G.MODELS for part in model.get("OwnedParts", [])]
    return {"SourceParts": sorted(set(part["Part"] for part in used)), "Placements": len(used),
            "ReusedInputTriangles": sum(part["InputTriangles"] for part in used),
            "SourcePrefabs": sorted(set(part["Source"] for part in used)),
            "Method": "Unity static-pose extraction with retained UVs; Blender reassembly, new hulls, routed pipes, geology, erosion, foliage and exact per-cell mesh clipping"}
