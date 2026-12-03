using System.Linq;
using TurnZero;
using UnityEditor;
using UnityEngine;

namespace TurnZero.Editor
{
    public static class WorldReadabilityPreview
    {
        public static object Create(int stage = 4)
        {
            GameObject previous = GameObject.Find("Readability comparison");
            if (previous != null)
            {
                Object.DestroyImmediate(previous);
            }

            BattleSession session = Object.FindObjectsByType<BattleSession>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
            Application.runInBackground = true;
            BattleConfiguration configuration = session.Configuration;
            LocalActorView[] sources = session.GetComponentsInChildren<LocalActorView>(true);
            GameObject root = new GameObject("Readability comparison");
            Camera camera = new GameObject("Readability Preview Camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.transform.rotation = Quaternion.Euler(56, 0, 0);
            camera.transform.position = new Vector3(0, 0, 1.5f) - camera.transform.forward * 40;
            camera.orthographic = true;
            camera.orthographicSize = 10.7f;
            camera.backgroundColor = new Color(0.018f, 0.026f, 0.04f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            foreach (Light source in session.GetComponentsInChildren<Light>(true))
            {
                GameObject light = Object.Instantiate(source.gameObject, root.transform);
                light.SetActive(stage >= 2 || source.name != "Object Fill Light");
            }

            FieldDefinition field = configuration.Fields[0];
            GameObject tilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/World/Tile.prefab");
            for (int y = -2; y <= 3; y++)
            {
                for (int x = -4; x <= 4; x++)
                {
                    LocalTileView tile = Object.Instantiate(tilePrefab, root.transform).GetComponent<LocalTileView>();
                    tile.transform.position = new Vector3(x * 3, 0, y * 3);
                    Sight sight = y == 3 ? (x >= 2 ? Sight.Unknown : Sight.Explored) : Sight.Visible;
                    TerrainKind terrain = y == 1 && (x == -4 || x == 4) ? TerrainKind.Wall :
                        y == -1 && x == -4 ? TerrainKind.LowObstacle : TerrainKind.Ground;
                    tile.UseFieldAppearance();
                    tile.Render(field.TileColor(x + 4, y + 2), sight, null, terrain,
                        field.Appearance.Deck, terrain == TerrainKind.Wall ? field.Appearance.Wall : field.Appearance.LowObstacle);
                }
            }

            for (int i = 0; i < 5; i++)
            {
                LocalActorView actor = Object.Instantiate(sources.First(source => source.EntityId == i + 1), root.transform);
                actor.Bind(camera);
                actor.Render(true, new GridCell(i, 0), new Vector3((i - 2) * 4.5f, 0, -3),
                    (i + 1).ToString(), LocalBattleWorld.Team(0), false);
                actor.RenderHealth(session.Rules.Characters[i].Health, session.Rules.Characters[i].Health, LocalBattleWorld.Team(0));
                foreach (Animator animator in actor.GetComponentsInChildren<Animator>(true))
                {
                    if (animator.runtimeAnimatorController == null)
                    {
                        continue;
                    }

                    animator.Rebind();
                    animator.Update(0);
                    animator.speed = 0;
                }
            }

            LocalActorView home = Object.Instantiate(sources.Single(source => source.EntityId == GameDefinitions.FirstBaseId), root.transform);
            home.Bind(camera);
            home.Render(true, new GridCell(0, 1), new Vector3(-9, 0, 3), "BASE", LocalBattleWorld.Team(0), false);

            string[] paths = { GameDefinitions.PortalEntrancePrefabPath, GameDefinitions.PortalExitPrefabPath,
                GameDefinitions.BeaconPrefabPath, GameDefinitions.ItemPrefabPath };
            string[] names = { "PORTAL IN", "PORTAL OUT", "VISION", "ITEM" };
            for (int i = 0; i < paths.Length; i++)
            {
                GameObject marker = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]), root.transform);
                marker.transform.position = new Vector3((i - 1) * 4.5f, 0.07f, 3);
                marker.GetComponent<LocalWorldMarkerView>().Render(names[i],
                    i == 3 ? new Color(0.96f, 0.72f, 0.25f) : LocalBattleWorld.Team(0), true, true, camera);
            }

            LocalActorView ghost = Object.Instantiate(sources.First(source => source.EntityId == 6), root.transform);
            ghost.Bind(camera);
            ghost.Render(true, new GridCell(0, 2), new Vector3(0, 0, 9), "LAST SEEN", Color.gray, false, true);
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (stage < 3 && renderer.name == "Ground shadow" ||
                    stage < 4 && (renderer.name.StartsWith("Signal locator") || renderer.name.StartsWith("Signal status crown") || renderer.name == "Core signal"))
                {
                    renderer.gameObject.SetActive(false);
                }

                if (stage < 2 && renderer.sharedMaterial.shader.name == "TurnZero/Readable Object")
                {
                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        materials[i] = new Material(materials[i]);
                        materials[i].shader = Shader.Find("Universal Render Pipeline/Lit");
                    }

                    renderer.sharedMaterials = materials;
                }
            }

            session.gameObject.SetActive(false);
            return new { camera = camera.name, frame = Time.frameCount, stage, models = 5, fog = "Visible / Explored / Unknown" };
        }
    }
}
