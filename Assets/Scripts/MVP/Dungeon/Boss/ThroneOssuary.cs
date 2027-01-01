using System.Linq;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Kostnice pod kostěným trůnem. Při dalším pádu v téže výpravě v ní zůstanou stejní strážci.</summary>
    public sealed class ThroneOssuary
    {
        private readonly DungeonBootstrap arena;
        private readonly RoomInstance room;
        private readonly BuiltFloor floor;
        private readonly EnemyController[] guards = new EnemyController[2];
        private readonly Vector2 entry;
        private Vector2 returnTo;

        public bool Below { get; private set; }

        private ThroneOssuary(DungeonBootstrap arena)
        {
            this.arena = arena;
            var crypt = arena.Config.FloorFor(5);
            var set = crypt.Layer.Rooms;
            floor = FloorBuilder.BuildSealedRoom(set, set.templates[0], new Vector2Int(0, -48), arena.transform);
            room = floor.Rooms[0];
            room.Template.floor.color = new Color(0.65f, 0.62f, 0.72f);
            entry = NearestFree(room.Interior.center + Vector2.left * 3f);
            var exitAt = NearestFree(room.Interior.center + Vector2.right * 3f);
            var cell = BuiltFloor.CellOf(exitAt - room.Origin);
            room.Template.floor.SetTile(new Vector3Int(cell.x, cell.y, 0), set.tiles[TileIdx.StairsUp]);
            var exit = new GameObject("OssuaryLadder").AddComponent<Interactable>();
            exit.transform.SetParent(floor.Root, false);
            exit.transform.position = exitAt;
            exit.prompt = () => Below ? Loc.T("F: Climb back to the throne room") : "";
            exit.onUse = Climb;
        }

        public static ThroneOssuary Create(DungeonBootstrap arena, OssuaryProgress saved = null)
        {
            var ossuary = new ThroneOssuary(arena);
            ossuary.Below = saved?.below ?? false;
            if (saved != null) ossuary.returnTo = new Vector2(saved.returnX, saved.returnY);
            for (int i = 0; i < ossuary.guards.Length; i++)
            {
                var previous = saved?.guards?.FirstOrDefault(e => e.index == i);
                if (saved != null && previous == null) continue;
                ossuary.AddGuard(i, previous);
            }
            return ossuary;
        }

        private void AddGuard(int index, EnemyProgress previous)
        {
            var crypt = arena.Config.FloorFor(5);
            var behavior = index == 0 ? EnemyBehavior.Shielded : EnemyBehavior.Archer;
            var definition = crypt.EnemyPool.FirstOrDefault(e => e.Behavior == behavior);
            if (definition == null) return;
            var at = previous != null
                ? NearestFree(new Vector2(previous.x, previous.y))
                : NearestFree(room.Interior.center + new Vector2(0.5f, index == 0 ? 2f : -2f));
            int seed = GameSession.State.Run.CurrentFloorSeed;
            var guard = EnemyController.Create(arena.Config, definition, GameSession.State.Run.Floor, -1, room.Area, at, arena.Player, seed + 701 + index);
            guard.Active = true;
            if (previous != null) guard.Restore(at, previous.hp, previous.maxHp, false, previous.alerted);
            guards[index] = guard;
        }

        private Vector2 NearestFree(Vector2 wanted)
        {
            if (floor.IsPassable(wanted)) return wanted;
            return floor.Passable.Select(cell => (Vector2)cell + Vector2.one * 0.5f)
                .OrderBy(point => (point - wanted).sqrMagnitude).ThenBy(point => point.x).ThenBy(point => point.y).First();
        }

        public void Fall(Vector2 safe)
        {
            var numbers = arena.Config.throne;
            arena.Player.FallAndReturn(numbers.fallDamage, entry, numbers.fallDaze);
            if (arena.Player.IsDead) return;
            returnTo = safe;
            Below = true;
            GameSession.Say(Loc.T("You fell into the ossuary. Find the ladder!"));
            arena.SaveProgress();
        }

        public void RestorePlayer(Vector2 at) => arena.Player.Place(NearestFree(at));

        private void Climb()
        {
            if (!Below) return;
            Below = false;
            arena.Player.Place(returnTo);
            arena.SaveProgress();
        }

        public OssuaryProgress Snapshot()
        {
            var saved = new OssuaryProgress { below = Below, returnX = returnTo.x, returnY = returnTo.y };
            saved.guards = guards.Select((guard, index) => (guard, index)).Where(e => e.guard != null && e.guard.Hp > 0f)
                .Select(e => new EnemyProgress { index = e.index, hp = e.guard.Hp, maxHp = e.guard.MaxHp,
                    x = e.guard.transform.position.x, y = e.guard.transform.position.y, alerted = e.guard.IsAlerted }).ToArray();
            return saved;
        }
    }
}
