using UnityEngine;

namespace TurnZero.Editor
{
    // Authors a continuous service yard outside the playable foundry grid.
    internal static class RelayFoundryBackdrop
    {
        internal static void Build()
        {
            RelayFoundryModels.Save("Service yard", root =>
            {
                RelayFoundryModels.Part(root.transform, "Environments/SM_Env_Ground_Tile_Floating_Platform_01",
                    new Vector3(0, -0.42f, 0), new Vector3(100, 0.6f, 108));
                RelayFoundryModels.Part(root.transform, "Environments/SM_Env_Floor_01",
                    new Vector3(0, -0.13f, 0), new Vector3(100, 0.1f, 108));
                foreach (int side in new[] { -1, 1 })
                {
                    for (int row = -7; row <= 7; row++)
                    {
                        RelayFoundryModels.Part(root.transform, "Environments/SM_Env_Floor_01",
                            new Vector3(side * 34, -0.07f, row * 6), new Vector3(8, 0.12f, 5.98f));
                    }

                    foreach (int end in new[] { -1, 1 })
                    {
                        RelayFoundryModels.Part(root.transform, "Environments/SM_Env_Floor_01",
                            new Vector3(side * 16, -0.07f, end * 49.5f), new Vector3(32, 0.12f, 8.98f));
                        RelayFoundryModels.Part(root.transform, "Buildings/SM_Bld_Warehouse_01",
                            new Vector3(side * 39, 3.1f, end * 33), new Vector3(8, 6.2f, 16), side < 0 ? 90 : -90);
                        RelayFoundryModels.Part(root.transform, "Buildings/SM_Bld_Power_03",
                            new Vector3(side * 38, 2.1f, end * 8), new Vector3(7, 4.2f, 9));
                        RelayFoundryModels.Part(root.transform, "Props/SM_Prop_Pipes_03",
                            new Vector3(side * 33, 0.55f, end * 10), new Vector3(7, 1.1f, 2.1f), 90);
                        RelayFoundryModels.Part(root.transform, "Props/SM_Prop_Crate_Large_01",
                            new Vector3(side * 33, 0.85f, end * 25), new Vector3(3.5f, 1.7f, 4.8f));
                        RelayFoundryModels.Part(root.transform, "Props/SM_Prop_Crate_Military_03",
                            new Vector3(side * 32, 0.55f, end * 20), new Vector3(2.5f, 1.1f, 1.8f));
                        RelayFoundryModels.Part(root.transform, "Props/SM_Prop_ControlPanel_02",
                            new Vector3(side * 31.3f, 0.6f, end * 12), new Vector3(0.65f, 1.2f, 0.65f), side * -90);
                        RelayFoundryModels.Part(root.transform, "Props/SM_Prop_Antenna",
                            new Vector3(side * 38, 3.5f, end * 46), new Vector3(1.5f, 7, 1.5f));
                        RelayFoundryModels.Part(root.transform, "Buildings/SM_Bld_Power_02",
                            new Vector3(side * 21, 1.6f, end * 50), new Vector3(8, 3.2f, 5.5f));
                        RelayFoundryModels.Part(root.transform, "Props/SM_Prop_Crate_Military_01",
                            new Vector3(side * 9, 0.55f, end * 50), new Vector3(3, 1.1f, 2.4f));
                    }

                    for (int row = -4; row <= 4; row++)
                    {
                        RelayFoundryModels.Part(root.transform, "Props/SM_Prop_Barrier_03",
                            new Vector3(side * 30.9f, 0.32f, row * 10), new Vector3(3.8f, 0.64f, 1.1f), 90);
                    }
                }

                // Keep the public perimeter cheap even when the whole yard is in view.
                RelayFoundryModels.Combine(root, "Service yard");
            });
        }
    }
}
