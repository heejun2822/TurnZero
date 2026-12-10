using System.Collections.Generic;
using UnityEngine;

namespace TurnZero
{
    // Synchronizes observed state transitions and persistent cosmetic instances.
    internal sealed class LocalBattleStateEffects
    {
        private readonly LocalBattleEffectsView effects;
        private readonly LocalFieldMap map;
        private readonly LocalActorsView actors;
        private readonly BattleSession session;
        private readonly BattleEffectLibrary library;
        private readonly Dictionary<string, LocalParticleEffect> loops = new Dictionary<string, LocalParticleEffect>();
        private readonly HashSet<string> used = new HashSet<string>();
        private readonly Dictionary<int, BattleUnit> units = new Dictionary<int, BattleUnit>();
        private readonly Dictionary<int, BattleStructure> structures = new Dictionary<int, BattleStructure>();
        private readonly Dictionary<int, GroundItem> items = new Dictionary<int, GroundItem>();
        private readonly Dictionary<int, BattleBase> bases = new Dictionary<int, BattleBase>();
        private readonly HashSet<GridCell> visible = new HashSet<GridCell>();
        private int turn;
        private bool initialized;

        internal LocalBattleStateEffects(LocalBattleEffectsView effects, LocalFieldMap map, LocalActorsView actors, BattleSession session)
        {
            this.effects = effects;
            this.map = map;
            this.actors = actors;
            this.session = session;
            library = session.Configuration.Effects;
        }

        internal void Render(BattleView view)
        {
            used.Clear();
            RenderUnits(view);
            RenderStructures(view);
            RenderItems(view);
            RenderBase(view.OwnBase, view.Player, true);
            RenderBase(view.EnemyBase, 1 - view.Player, view.EnemyBaseVisible || session.RevealAll);

            foreach (FireZone fire in view.Fires)
            {
                foreach (GridCell cell in BattleCombat.EffectArea(session.Rules, fire.Cell, fire.Area))
                {
                    if (fire.Owner == view.Player || view.Visible.Contains(cell))
                    {
                        Loop($"fire/{fire.Id}/{cell}", library.FireTile, cell, 0.08f);
                    }
                }
            }

            List<string> removed = new List<string>();
            foreach (KeyValuePair<string, LocalParticleEffect> loop in loops)
            {
                if (!used.Contains(loop.Key))
                {
                    loop.Value.Remove();
                    removed.Add(loop.Key);
                }
            }

            foreach (string key in removed)
            {
                loops.Remove(key);
            }

            visible.Clear();
            visible.UnionWith(view.Visible);
            turn = view.Turn;
            initialized = true;
        }

        private void RenderUnits(BattleView view)
        {
            HashSet<int> present = new HashSet<int>();
            foreach (BattleUnit unit in view.Units)
            {
                if (!unit.Placed)
                {
                    continue;
                }

                present.Add(unit.Id);
                CharacterBattleEffects character = effects.Character(unit.Id);
                LocalActorView actor = actors.FindActor(unit.Id);
                Vector3 point = actor != null ? actor.transform.position : map.Position(unit.Cell);
                if (units.TryGetValue(unit.Id, out BattleUnit previous))
                {
                    if (previous.Alive && !unit.Alive)
                    {
                        Burst(character.Death, unit.Cell, 0.6f);
                    }

                    if (unit.Alive && previous.Alive)
                    {
                        bool wasStealth = BattleStatusEffects.Has(previous, StatusEffectKind.Stealth, turn);
                        bool stealth = BattleStatusEffects.Has(unit, StatusEffectKind.Stealth, view.Turn);
                        if (wasStealth != stealth)
                        {
                            effects.Spawn(library.Stealth, point + Vector3.up * 0.5f, new[] { unit.Cell });
                        }

                        if (unit.Owner == view.Player && previous.Equipment != unit.Equipment && unit.Equipment >= 0)
                        {
                            effects.Spawn(library.EquipmentCraft, point + Vector3.up * 0.7f, new[] { unit.Cell });
                        }
                    }
                }

                if (unit.Alive)
                {
                    if (unit.Rooted(view.Turn))
                    {
                        Loop($"root/{unit.Id}/active", library.RootActive, unit.Cell, 0.15f, actor);
                    }

                    foreach (StatusEffect status in unit.Effects)
                    {
                        if (status.Kind == StatusEffectKind.Root && status.StartTurn > view.Turn)
                        {
                            Loop($"root/{unit.Id}/pending", library.RootPending, unit.Cell, 0.08f, actor);
                            break;
                        }
                    }
                }

                units[unit.Id] = unit.Copy();
            }

            List<int> absent = new List<int>();
            foreach (KeyValuePair<int, BattleUnit> entry in units)
            {
                if (present.Contains(entry.Key))
                {
                    continue;
                }

                BattleUnit previous = entry.Value;
                if (previous.Alive && view.Visible.Contains(previous.Cell) &&
                    (view.FindKnownEnemy(previous.Id)?.Unit.Health ?? 1) <= 0)
                {
                    Burst(effects.Character(previous.Id).Death, previous.Cell, 0.6f);
                }

                absent.Add(entry.Key);
            }

            foreach (int id in absent)
            {
                units.Remove(id);
            }
        }

        private void RenderStructures(BattleView view)
        {
            Dictionary<int, BattleStructure> observed = new Dictionary<int, BattleStructure>();
            foreach (BattleStructure structure in view.Structures)
            {
                if (structure.Owner != view.Player && !view.Visible.Contains(structure.Cell) && !session.RevealAll)
                {
                    continue;
                }

                observed[structure.Id] = structure.Copy();
                bool beacon = structure.Kind == StructureKind.Beacon;
                if (structures.TryGetValue(structure.Id, out BattleStructure previous))
                {
                    if (!previous.Completed && structure.Completed || !structure.Completed && turn != view.Turn)
                    {
                        Burst(library.StructureComplete, structure.Cell, 0.2f);
                    }
                }
                else if (initialized && (visible.Contains(structure.Cell) || structure.Owner == view.Player))
                {
                    Burst(beacon || structure.Completed ? library.StructureComplete : library.EquipmentCraft, structure.Cell, 0.2f);
                }

                GameObject prefab = beacon ? library.Beacon : !structure.Completed ? library.PortalBuilding :
                    structure.Kind == StructureKind.PortalEntrance ? library.PortalEntrance : library.PortalExit;
                if (!beacon && structure.Completed)
                {
                    FieldAppearance appearance = session.Field.Appearance;
                    GameObject planar = structure.Kind == StructureKind.PortalEntrance
                        ? appearance?.PortalEntranceEffect : appearance?.PortalExitEffect;
                    if (planar != null)
                    {
                        prefab = planar;
                    }
                }

                Loop($"structure/{structure.Id}/{(structure.Completed ? "active" : "building")}", prefab, structure.Cell, beacon ? 0.9f : 0.35f);
            }

            foreach (BattleStructure previous in structures.Values)
            {
                if (!observed.ContainsKey(previous.Id) &&
                    (previous.Owner == view.Player || view.Visible.Contains(previous.Cell)))
                {
                    Burst(previous.Kind != StructureKind.Beacon && previous.Health > 0
                        ? library.TeleportDeparture : library.StructureDeath, previous.Cell, 0.3f);
                }
            }

            structures.Clear();
            foreach (KeyValuePair<int, BattleStructure> entry in observed)
            {
                structures.Add(entry.Key, entry.Value);
            }
        }

        private void RenderItems(BattleView view)
        {
            Dictionary<int, GroundItem> observed = new Dictionary<int, GroundItem>();
            foreach (GroundItem item in view.Items)
            {
                if (!view.Visible.Contains(item.Cell))
                {
                    continue;
                }

                observed[item.Id] = item.Copy();
                Loop($"item/{item.Id}", library.ItemIdle, item.Cell, 0.65f);
                if (!items.ContainsKey(item.Id) && visible.Contains(item.Cell))
                {
                    Burst(library.ItemSpawn, item.Cell, 0.1f);
                }
            }

            foreach (GroundItem previous in items.Values)
            {
                if (!observed.ContainsKey(previous.Id) && view.Visible.Contains(previous.Cell))
                {
                    Burst(library.ItemPickup, previous.Cell, 0.5f);
                }
            }

            items.Clear();
            foreach (KeyValuePair<int, GroundItem> entry in observed)
            {
                items.Add(entry.Key, entry.Value);
            }
        }

        private void RenderBase(BattleBase home, int owner, bool observed)
        {
            if (home == null || !home.Placed || !observed)
            {
                bases.Remove(owner);
                return;
            }

            if (bases.TryGetValue(owner, out BattleBase previous) && previous.Health > 0 && home.Health <= 0)
            {
                Burst(library.BaseDeath, home.Cell, 0.6f);
            }

            if (home.Health > 0)
            {
                Loop($"base/{owner}", library.BaseIdle, home.Cell, 1.1f);
            }

            bases[owner] = home.Copy();
        }

        private void Loop(string key, GameObject prefab, GridCell cell, float height, LocalActorView actor = null)
        {
            used.Add(key);
            if (!loops.TryGetValue(key, out LocalParticleEffect effect))
            {
                effect = effects.Spawn(prefab, map.Position(cell) + Vector3.up * height, new[] { cell }, -1);
                loops.Add(key, effect);
            }

            effect.SetCells(new[] { cell });
            if (actor != null)
            {
                effect.Follow(actor.transform, Vector3.up * height);
            }
        }

        private void Burst(GameObject prefab, GridCell cell, float height)
        {
            effects.Spawn(prefab, map.Position(cell) + Vector3.up * height, new[] { cell });
        }

        internal void Clear()
        {
            loops.Clear();
            used.Clear();
            units.Clear();
            structures.Clear();
            items.Clear();
            bases.Clear();
            visible.Clear();
            turn = 0;
            initialized = false;
        }
    }
}
