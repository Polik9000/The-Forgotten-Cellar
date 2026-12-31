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
        public static List<(SpawnEntry entry, Vector2 pos)> Place(IReadOnlyList<SpawnEntry> plan, BuiltFloor floor, System.Random rng,
            System.Predicate<string> standsAsChest = null, System.Func<string, float> radius = null)
        {
            var result = new List<(SpawnEntry entry, Vector2 pos)>();
            var packAnchor = new Dictionary<int, Vector2>();
            var roomNext = new Dictionary<int, int>();
            var taken = new HashSet<Vector2>();

            foreach (var entry in plan)
            {
                var room = floor.Rooms[entry.RoomId];
                bool Fits(Vector2 point)
                {
                    if (!room.Interior.Contains(point) || !floor.IsPassable(point)) return false;
                    foreach (var other in result)
                    {
                        if (other.entry.RoomId != entry.RoomId) continue;
                        float gap = radius(entry.EnemyId) + radius(other.entry.EnemyId);
                        if ((other.pos - point).sqrMagnitude < gap * gap) return false;
                    }
                    return true;
                }
                if (standsAsChest != null && standsAsChest(entry.EnemyId))
                {
                    var spots = room.AnchorPositions(RoomAnchorKind.ChestSpawn)
                        .FindAll(p => !taken.Contains(p) && (radius == null || Fits(p)));
                    if (spots.Count == 0 && radius != null) continue;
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

                if (radius != null)
                {
                    Vector2? best = Fits(anchor) ? anchor : (Vector2?)null;
                    if (!best.HasValue)
                    {
                        float nearest = float.PositiveInfinity;
                        for (float y = room.Interior.yMin + 0.5f; y < room.Interior.yMax; y += 0.5f)
                            for (float x = room.Interior.xMin + 0.5f; x < room.Interior.xMax; x += 0.5f)
                            {
                                var candidate = new Vector2(x, y);
                                float distance = (candidate - anchor).sqrMagnitude;
                                if (distance >= nearest || !Fits(candidate)) continue;
                                nearest = distance;
                                best = candidate;
                            }
                    }
                    if (best.HasValue) result.Add((entry, best.Value));
                    continue;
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
