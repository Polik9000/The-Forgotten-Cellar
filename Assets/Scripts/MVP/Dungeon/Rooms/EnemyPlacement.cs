using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Rozmístí nepřátele z plánu (EnemySpawnPlanner) na kotvy EnemySpawn: smečka drží u jedné kotvy své místnosti,
    /// různé smečky v jedné místnosti berou různé kotvy (dokola; na už obsazené kotvě se postaví vedle). Žádný výpočet nezávisí na Unity objektech kromě BuiltFloor.
    /// </summary>
    public static class EnemyPlacement
    {
        /// <summary>Největší posun člena smečky od kotvy v jednotkách světa.</summary>
        public const float PackSpread = 0.7f;
        private const int OffsetTries = 16;

        /// <param name="standsAsChest">Kdo (Id) nestojí na kotvě nepřátel, ale na místě truhly (mimik). Null = nikdo.</param>
        public static List<(SpawnEntry entry, Vector2 pos)> Place(IReadOnlyList<SpawnEntry> plan, BuiltFloor floor, System.Random rng, System.Predicate<string> standsAsChest = null)
        {
            var result = new List<(SpawnEntry, Vector2)>();
            var packAnchor = new Dictionary<int, Vector2>();
            var roomNext = new Dictionary<int, int>();
            var taken = new HashSet<Vector2>();

            foreach (var entry in plan)
            {
                var room = floor.Rooms[entry.RoomId];
                if (standsAsChest != null && standsAsChest(entry.EnemyId))
                {
                    var spots = room.AnchorPositions(RoomAnchorKind.ChestSpawn).FindAll(p => !taken.Contains(p));
                    var spot = spots.Count > 0 ? spots[rng.Next(spots.Count)] : room.Interior.center;
                    taken.Add(spot);
                    result.Add((entry, spot));
                    continue;
                }
                bool first = !packAnchor.TryGetValue(entry.PackId, out var anchor);
                if (first)
                {
                    var anchors = room.AnchorPositions(RoomAnchorKind.EnemySpawn);
                    if (anchors.Count == 0) anchor = room.Interior.center;
                    else
                    {
                        if (!roomNext.TryGetValue(room.Id, out int next)) next = rng.Next(anchors.Count);
                        anchor = anchors[next % anchors.Count];
                        roomNext[room.Id] = next + 1;
                    }
                    packAnchor[entry.PackId] = anchor;
                }

                var pos = anchor;
                if (!first || !taken.Add(anchor))
                {
                    for (int i = 0; i < OffsetTries; i++)
                    {
                        float angle = (float)(rng.NextDouble() * System.Math.PI * 2);
                        float dist = (float)(0.25 + rng.NextDouble() * (PackSpread - 0.25));
                        var cand = anchor + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist;
                        if (floor.IsPassable(cand) && room.Interior.Contains(cand)) { pos = cand; break; }
                    }
                }
                result.Add((entry, pos));
            }
            return result;
        }
    }
}
