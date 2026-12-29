"""Verify the mesh interchange used for Blender kitbashing without changing files."""
import json
from pathlib import Path

source = Path(__file__).resolve().parent / "Sources/MechWorld/OwnedParts.json"
catalog = json.loads(source.read_text(encoding="utf-8-sig"))
for part in catalog["Parts"]:
    aligned = 0
    reversed_faces = 0
    for mesh in part["Meshes"]:
        positions = mesh["Positions"]
        normals = mesh["Normals"]
        indices = mesh["Triangles"]
        assert len(positions) == len(normals)
        assert len(mesh["UV"]) * 3 == len(positions) * 2
        assert min(indices) >= 0 and max(indices) < len(positions) // 3
        for index in range(0, len(indices), 3):
            a, b, c = [positions[vertex * 3:vertex * 3 + 3] for vertex in indices[index:index + 3]]
            ab = [b[axis] - a[axis] for axis in range(3)]
            ac = [c[axis] - a[axis] for axis in range(3)]
            cross = [ab[1] * ac[2] - ab[2] * ac[1], ab[2] * ac[0] - ab[0] * ac[2], ab[0] * ac[1] - ab[1] * ac[0]]
            normal = normals[indices[index] * 3:indices[index] * 3 + 3]
            dot = sum(cross[axis] * normal[axis] for axis in range(3))
            aligned += dot > 0.0000001
            reversed_faces += dot < -0.0000001
    print(part["Name"], "aligned", aligned, "reversed", reversed_faces)
    assert aligned > reversed_faces, part["Name"]
