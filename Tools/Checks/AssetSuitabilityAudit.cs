Dictionary<string, object> Describe(GameObject root)
{
    Renderer[] all = root.GetComponentsInChildren<Renderer>(true);
    HashSet<Renderer> lower = new HashSet<Renderer>();
    foreach (LODGroup group in root.GetComponentsInChildren<LODGroup>(true))
    {
        foreach (LOD lod in group.GetLODs().Skip(1))
        {
            lower.UnionWith(lod.renderers);
        }
    }

    bool Included(Renderer renderer)
    {
        if (!renderer.enabled || renderer.GetComponent<TMPro.TMP_Text>() != null || lower.Contains(renderer))
        {
            return false;
        }

        Transform current = renderer.transform;
        while (current != null)
        {
            if (!current.gameObject.activeSelf)
            {
                return false;
            }

            if (current == root.transform)
            {
                break;
            }

            current = current.parent;
        }

        return true;
    }

    Renderer[] renderers = all.Where(Included).ToArray();
    List<Mesh> meshes = new List<Mesh>();
    foreach (Renderer renderer in renderers)
    {
        MeshFilter filter = renderer.GetComponent<MeshFilter>();
        Mesh mesh = filter != null ? filter.sharedMesh : renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh : null;
        if (mesh != null)
        {
            meshes.Add(mesh);
        }
    }

    Material[] materials = renderers.SelectMany(renderer => renderer.sharedMaterials).Where(material => material != null).Distinct().ToArray();
    Texture[] textures = materials.SelectMany(material => material.GetTexturePropertyNames().Select(material.GetTexture))
        .Where(texture => texture != null).Distinct().ToArray();
    return new Dictionary<string, object>
    {
        ["name"] = root.name,
        ["path"] = AssetDatabase.GetAssetPath(root),
        ["renderersLOD0"] = renderers.Length,
        ["trianglesLOD0"] = meshes.Sum(mesh => Enumerable.Range(0, mesh.subMeshCount).Sum(index => (long)mesh.GetIndexCount(index) / 3)),
        ["verticesLOD0"] = meshes.Sum(mesh => (long)mesh.vertexCount),
        ["materialSlotsLOD0"] = renderers.Sum(renderer => renderer.sharedMaterials.Length),
        ["uniqueMaterials"] = materials.Length,
        ["uniqueTextures"] = textures.Length,
        ["textureRuntimeMiB"] = Math.Round(textures.Sum(texture => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture)) / 1048576.0, 2),
        ["textures"] = textures.Select(texture => new { texture.name, texture.width, texture.height,
            path = AssetDatabase.GetAssetPath(texture), runtimeBytes = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture),
            format = texture is Texture2D image ? image.format.ToString() : texture.GetType().Name }).ToArray(),
        ["shaders"] = materials.Select(material => material.shader.name).Distinct().ToArray()
    };
}

List<object> fields = new List<object>();
TurnZero.BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<TurnZero.BattleConfiguration>(TurnZero.GameDefinitions.BattleConfigurationPath);
foreach (TurnZero.FieldDefinition field in configuration.Fields)
{
    fields.Add(new
    {
        field.DisplayName,
        path = AssetDatabase.GetAssetPath(field),
        terrain = Describe(field.TerrainMap.gameObject),
        backdrop = Describe(field.Appearance.Backdrop),
        wall = Describe(field.Appearance.Wall),
        cover = Describe(field.Appearance.LowObstacle),
        deckMesh = AssetDatabase.GetAssetPath(field.Appearance.Deck),
        deckTriangles = Enumerable.Range(0, field.Appearance.Deck.subMeshCount).Sum(index => (long)field.Appearance.Deck.GetIndexCount(index) / 3)
    });
}

string[] cityNames = { "SM_Bld_Power_01", "SM_Bld_Power_02", "SM_Bld_Power_03", "SM_Bld_Power_04", "SM_Bld_Warehouse_01",
    "SM_Prop_Crate_Military_01", "SM_Prop_Box_RobotParts_01", "SM_Prop_Antenna", "SM_Prop_Barrier_03",
    "SM_Bld_Section_Wall_01", "SM_Prop_Pillar_03", "SM_Env_Floor_01", "SM_Env_Ground_Tile_01" };
List<object> sources = new List<object>();
foreach (string name in cityNames)
{
    string path = AssetDatabase.FindAssets(name + " t:Prefab", new[] { TurnZero.GameDefinitions.SyntyCityPrefabRoot })
        .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(candidate => System.IO.Path.GetFileNameWithoutExtension(candidate) == name);
    if (path != null)
    {
        sources.Add(Describe(AssetDatabase.LoadAssetAtPath<GameObject>(path)));
    }
}

return new { fields, sources };
