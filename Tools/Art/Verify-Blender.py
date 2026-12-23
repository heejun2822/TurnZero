"""Verify local Blender modeling, FBX round-trip, and CPU rendering."""

import argparse
import json
from pathlib import Path
import sys

import bpy
from mathutils import Vector


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    output = parser.parse_args(arguments).output.resolve()
    output.mkdir(parents=True, exist_ok=False)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.5))
    model = bpy.context.object
    model.name = "CalibrationCube"
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    material = bpy.data.materials.new("CalibrationMetal")
    shader = material.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (0.18, 0.28, 0.32, 1.0)
    shader.inputs["Metallic"].default_value = 0.35
    shader.inputs["Roughness"].default_value = 0.4
    model.data.materials.append(material)

    fbx_path = output / "CalibrationCube.fbx"
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=True,
        object_types={"MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_anim=False,
        add_leaf_bones=False,
    )

    bpy.ops.object.camera_add(location=(2.4, -3.0, 2.0))
    camera = bpy.context.object
    camera.rotation_euler = (Vector((0.0, 0.0, 0.5)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 2.1
    scene.camera = camera
    bpy.ops.object.light_add(type="AREA", location=(2.0, -3.0, 4.0))
    light = bpy.context.object
    light.data.energy = 500.0
    light.data.shape = "DISK"
    light.data.size = 3.0
    light.rotation_euler = (Vector((0.0, 0.0, 0.5)) - light.location).to_track_quat("-Z", "Y").to_euler()
    scene.world = bpy.data.worlds.new("CalibrationWorld")
    scene.world.color = (0.12, 0.12, 0.12)
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 16
    scene.render.resolution_x = 256
    scene.render.resolution_y = 256
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    preview_path = output / "preview.png"
    scene.render.filepath = str(preview_path)
    blend_path = output / "CalibrationCube.blend"
    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
    bpy.ops.render.render(write_still=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(fbx_path))
    meshes = [item for item in bpy.context.scene.objects if item.type == "MESH"]
    assert len(meshes) == 1, "FBX must contain only the calibration mesh."
    imported = meshes[0]
    assert all(abs(size - 1.0) < 0.0001 for size in imported.dimensions), "FBX scale changed."
    assert imported.location.length < 0.0001, "Ground pivot moved during FBX export."
    assert len(imported.data.materials) == 1, "FBX material reference is missing."
    imported.data.calc_loop_triangles()
    assert len(imported.data.loop_triangles) == 12, "Unexpected FBX topology."
    assert preview_path.read_bytes().startswith(b"\x89PNG\r\n\x1a\n"), "PNG preview is invalid."

    report = {
        "BlenderVersion": bpy.app.version_string,
        "BlendFile": str(blend_path),
        "FbxFile": str(fbx_path),
        "PreviewFile": str(preview_path),
        "DimensionsMeters": list(imported.dimensions),
        "Triangles": len(imported.data.loop_triangles),
        "FbxRoundTrip": "passed",
        "CpuRender": "passed",
    }
    (output / "verification.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()
