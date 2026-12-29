import bpy
for obj in bpy.data.objects:
    if obj.name.startswith("DesertCoverDomino_") and obj.type == "MESH":
        print(obj.name, "local", [(min(v.co[a] for v in obj.data.vertices), max(v.co[a] for v in obj.data.vertices)) for a in range(3)], "position", obj.location[:])
