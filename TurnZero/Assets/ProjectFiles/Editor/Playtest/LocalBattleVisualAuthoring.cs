using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace TurnZero.Editor
{
    public static class LocalBattleVisualAuthoring
    {
        [MenuItem("TurnZero/Local Playtest/Apply character and field presentation")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before updating battle presentation.");
            }

            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);

            foreach (FieldDefinition field in configuration.Fields)
            {
                field.TileSpacing = 3;
                EditorUtility.SetDirty(field);
            }

            LocalCharacterModelAuthoring.Apply(configuration);
            LocalCharacterPortraitAuthoring.Apply(configuration);
            LocalWorldPropAuthoring.Apply(configuration);
            ResizeFloorPrefab();
            string path = GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);

            try
            {
                LocalFieldMap map = root.GetComponentInChildren<LocalFieldMap>(true);
                LocalActorView[] actors = root.GetComponentsInChildren<LocalActorView>(true);
                GridCell[] cells = Array.ConvertAll(actors, actor => map.WorldToCell(actor.transform.position));
                LocalFieldMapBuilder.UpdateGeometry(map);

                for (int i = 0; i < actors.Length; i++)
                {
                    LocalActorView actor = actors[i];
                    actor.transform.position = map.Position(cells[i]);
                    LocalPlaytestBuilder.UpdateActorOverlays(actor);
                    Transform model = actor.transform.Find("Model");
                    LocalPlaytestBuilder.Wire(actor,
                        ("modelParts", model.GetComponentsInChildren<Renderer>(true)),
                        ("teamParts", model.GetComponentsInChildren<Renderer>(true)
                            .Where(renderer => renderer.name == "Team marker" || renderer.name.Contains("Scarf") || renderer.name.Contains("Banner")).ToArray()));
                }

                LocalCompactHudAuthoring.ApplyDeathMarks(root.GetComponentInChildren<LocalBattleHud>(true));
                LocalCompactHudAuthoring.ResizeWorldOrders(root.GetComponentInChildren<LocalBattleHud>(true));

                if (map.LayoutError() != null)
                {
                    throw new InvalidOperationException(map.LayoutError());
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            ResizePalette();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("TurnZero/Local Playtest/Apply character overlay sizes")]
        public static void UpdateOverlays()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before updating character overlays.");
            }

            string path = GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);

            try
            {
                foreach (LocalActorView actor in root.GetComponentsInChildren<LocalActorView>(true))
                {
                    LocalPlaytestBuilder.UpdateActorOverlays(actor);
                }

                LocalCompactHudAuthoring.ResizeWorldOrders(root.GetComponentInChildren<LocalBattleHud>(true));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ResizeFloorPrefab()
        {
            string path = GameDefinitions.AssetRoot + "Prefabs/World/Tile.prefab";
            GameObject tile = PrefabUtility.LoadPrefabContents(path);

            try
            {
                tile.transform.Find("Surface").localScale = new Vector3(2.8f, 0.16f, 2.8f);
                tile.transform.Find("Range outline").localScale = new Vector3(2.94f, 0.08f, 2.94f);
                PrefabUtility.SaveAsPrefabAsset(tile, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(tile);
            }
        }

        private static void ResizePalette()
        {
            GameObject palette = PrefabUtility.LoadPrefabContents(GameDefinitions.FieldPalettePath);

            try
            {
                LocalTileView[] tiles = palette.GetComponentsInChildren<LocalTileView>(true);
                Vector3Int[] cells = Array.ConvertAll(tiles, tile => tile.GetComponentInParent<Tilemap>().WorldToCell(tile.transform.position));
                palette.GetComponent<Grid>().cellSize = new Vector3(3, 3, 1);

                for (int i = 0; i < tiles.Length; i++)
                {
                    Tilemap map = tiles[i].GetComponentInParent<Tilemap>();
                    tiles[i].transform.position = map.GetCellCenterWorld(cells[i]);
                }

                PrefabUtility.SaveAsPrefabAsset(palette, GameDefinitions.FieldPalettePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(palette);
            }
        }
    }
}
