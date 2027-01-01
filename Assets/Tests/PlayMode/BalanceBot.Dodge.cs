#if UNITY_EDITOR
using System.Collections.Generic;
using TFC.Core;
using TFC.Game;
using UnityEngine;

namespace TFC.Tests.PlayMode
{
    /// <summary>
    /// Uhýbání běžným nepřátelům. Bot nereaguje okamžitě: hrozbu musí vidět aspoň <see cref="ReactionFrames"/> snímků (0,2 s), jako
    /// člověk. S <see cref="careful"/> = false jen stojí a bije; tak se měří, že bez uhýbání hra vyhrát nejde.
    /// </summary>
    public partial class BalanceBot
    {
        private static int ReactionFrames => Novice ? 18 : 6;
        /// <summary>Kdo je rychlejší (krysa, pavouček), před tím se couvat nevyplatí (podíl rychlosti hráče).</summary>
        private const float KiteSpeed = 0.65f;

        private bool careful = true;
        private int leavingZone = -1;
        private readonly Dictionary<int, int> noticed = new Dictionary<int, int>();

        /// <summary>Všiml si už bot hrozby? Volá se každý snímek, kdy hrozba trvá.</summary>
        /// <param name="canMiss">Novic ji může přehlédnout; false = jen se opozdí.</param>
        private bool Noticed(Component threat, bool canMiss = true)
        {
            int id = threat.GetInstanceID();
            // hrozba, která mezitím zmizela, začíná znovu
            if (!noticed.TryGetValue(id, out int since) || seenLast[id] < frame - 1)
            {
                noticed[id] = since = frame;
                // losuje se jednou za hrozbu, ne každý snímek, jinak by skoro vždycky nakonec uhnul
                if (Novice) { if (rolls.NextDouble() < NoviceMiss) missed.Add(id); else missed.Remove(id); }
            }
            seenLast[id] = frame;
            return frame - since >= ReactionFrames && !(canMiss && missed.Contains(id));
        }
        private readonly Dictionary<int, int> seenLast = new Dictionary<int, int>();

        /// <summary>Na jakou vzdálenost nepřítel hráče zasáhne.</summary>
        private static float ContactRange(EnemyController e) => e.Radius + e.Definition.AttackRange + 0.35f;

        /// <summary>Jak blízko k nepříteli bot jde: opatrný se drží těsně za jeho dosahem, pořád na dosah vlastní zbraně.</summary>
        private float Standoff(EnemyController e) => Ranged ? Mathf.Min(4.5f, Reach - 0.3f) : careful ? Mathf.Clamp(ContactRange(e) + 0.15f, 1f, PlayerController.AttackReach - 0.2f) : 1.2f;

        /// <summary>Uhne, když něco hrozí, a vrátí true (pohyb je nastavený). Bít může dál.</summary>
        /// <param name="kite">Smí i couvat před pomalými nepřáteli; cestou k truhle ne, nikdy by nedošel.</param>
        private bool Evade(Vector2 pos, bool kite)
        {
            if (!careful) return false;
            foreach (var shot in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                Vector2 to = pos - (Vector2)shot.transform.position, dir = shot.velocity.normalized;
                float ahead = Vector2.Dot(to, dir), side = Mathf.Abs(to.x * dir.y - to.y * dir.x);
                if (ahead < 0 || ahead > 5f || side > 0.75f || !Noticed(shot)) continue;
                Escape();
                return Move(SideStep(pos, shot.transform.position));
            }
            if (LeaveCracks(pos) || LeaveZone(pos)) return true;
            EnemyController close = null; float closest = float.MaxValue;
            foreach (var e in EnemyController.All)
            {
                if (e == null || !e.Active || !e.CanBeHit) continue;
                Vector2 at = e.transform.position;
                float d = Vector2.Distance(pos, at);
                bool dogRuns = e.Brain is DogAI dog && (dog.AimLocked || dog.Phase == ChargerPhase.Charge);
                if (dogRuns && d < 6f && Noticed(e)) { Escape(); return Move(SideStep(pos, at)); }
                // jazyk ropuchy: zmizet z dosahu, nebo dojít až k ní
                if (e.Brain is ToadAI toad && toad.Committed && Noticed(e)) { Escape(); return Move(d < e.Definition.TongueRange * 0.5f ? (at - pos).normalized : FleeDir(pos, at)); }
                if (e.IsWindingUp && !(e.Brain is GolemAI) && d < ContactRange(e) + 0.4f && Noticed(e) && !input.HoldAbility) { Escape(); return Move(FleeDir(pos, at)); }
                if (d < closest) { closest = d; close = e; }
            }
            if (!kite || Novice || close == null || closest >= (Ranged ? 3f : ContactRange(close) + 0.05f)) return false;
            // omráčený pes nic nedělá, toho je potřeba využít
            if (close.Brain is DogAI) return false;
            if (close.Definition.Speed > (Ranged ? 0.9f : KiteSpeed) * GameSession.Character.MoveSpeed) return false;
            return Move(FleeDir(pos, close.transform.position));
        }

        /// <summary>Odejde z místa, kam za chvíli dopadne rána.</summary>
        private bool LeaveZone(Vector2 pos)
        {
            foreach (var z in DangerZone.All)
            {
                if (!z.Armed || !z.Contains(pos, 0.35f) || !Noticed(z)) continue;
                leavingZone = frame;
                Escape();
                return Move(WayOut(pos));
            }
            return false;
        }

        private static bool InZone(Vector2 p, float margin)
        {
            foreach (var z in DangerZone.All) if (z.Armed && z.Contains(p, margin)) return true;
            return false;
        }

        /// <summary>
        /// Směr k nejbližšímu místu mimo dopad, na které se dá dojít (po buňkách, takže ne do zdi). Vybrané místo platí, dokud je bezpečné,
        /// jinak by bot mezi dvěma stejně dobrými směry kmital.
        /// </summary>
        private Vector2 WayOut(Vector2 pos)
        {
            var here = BuiltFloor.CellOf(pos);
            if (!outCell.HasValue || outFrame < frame - 2 || !SafeCells.Contains(outCell.Value) || InZone(Middle(outCell.Value), 0.3f))
            {
                outCell = null;
                outFrom.Clear();
                outFrom[here] = here;
                var queue = new Queue<Vector2Int>();
                queue.Enqueue(here);
                while (queue.Count > 0 && outFrom.Count < 200)
                {
                    var c = queue.Dequeue();
                    if (!InZone(Middle(c), 0.3f)) { outCell = c; break; }
                    foreach (var step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                        if (SafeCells.Contains(c + step) && !outFrom.ContainsKey(c + step)) { outFrom[c + step] = c; queue.Enqueue(c + step); }
                }
                if (outCell == null) return FleeDir(pos, pos + Vector2.up);
            }
            outFrame = frame;
            // první krok cesty z buňky, ve které bot právě stojí
            var at = BuiltFloor.CellOf(pos);
            var next = outCell.Value;
            while (outFrom.TryGetValue(next, out var before) && before != next && before != at) next = before;
            var to = Middle(next) - pos;
            return to.magnitude < 0.05f ? Vector2.zero : to.normalized;
        }
        private Vector2Int? outCell;
        private int outFrame = -10;
        private readonly Dictionary<Vector2Int, Vector2Int> outFrom = new Dictionary<Vector2Int, Vector2Int>();
        private static Vector2 Middle(Vector2Int c) => new Vector2(c.x + 0.5f, c.y + 0.5f);

        /// <summary>Do vyznačeného místa se nevchází, počká se, až rána dopadne.</summary>
        private void WaitOutside(Vector2 pos)
        {
            if (Novice) return; // novic do vyznačeného místa klidně vejde a reaguje až uvnitř
            if (careful && input.Move != Vector2.zero && !InZone(pos, 0.2f) && InZone(pos + input.Move * 0.4f, 0.2f)) { input.Move = Vector2.zero; nav.Reset(); }
        }

        private readonly HashSet<Vector2Int> walkable = new HashSet<Vector2Int>();
        private DungeonBootstrap walkableOf;

        /// <summary>Kudy bot chodí: podlaha bez hrotů a propadel. Vidí je i člověk.</summary>
        private HashSet<Vector2Int> Walkable
        {
            get
            {
                if (walkableOf == dg) return walkable;
                walkableOf = dg;
                walkable.Clear();
                walkable.UnionWith(dg.Floor.Passable);
                walkable.ExceptWith(dg.Floor.Solid);
                foreach (var t in dg.Traps) if (!(t is DartTrap)) walkable.Remove(BuiltFloor.CellOf(t.Position));
                return walkable;
            }
        }

        /// <summary>Totéž v aréně, která se mění: bez pastí mistra lovce, propadlé podlahy a balvanů.</summary>
        private HashSet<Vector2Int> SafeCells
        {
            get
            {
                if (HunterSnare.All.Count == 0 && ArenaGround.Current == null) return Walkable;
                if (safeFrame == frame) return safe;
                safeFrame = frame;
                safe.Clear();
                foreach (var c in Walkable)
                {
                    var middle = new Vector2(c.x + 0.5f, c.y + 0.5f);
                    if (ArenaGround.Current != null && !ArenaGround.Current.IsSafe(middle)) continue;
                    if (!RisenRock.Covers(middle)) safe.Add(c);
                }
                foreach (var s in HunterSnare.All) safe.Remove(BuiltFloor.CellOf(s.transform.position));
                return safe;
            }
        }
        private readonly HashSet<Vector2Int> safe = new HashSet<Vector2Int>();
        private int safeFrame = -1;

        /// <summary>Podlaha pod ním praská: jde na nejbližší pevné místo.</summary>
        private bool LeaveCracks(Vector2 pos)
        {
            var ground = ArenaGround.Current;
            if (ground == null || ground.IsSafe(pos) || !Noticed(ground, false)) return false;
            var here = BuiltFloor.CellOf(pos);
            Vector2 best = pos; float dist = float.MaxValue;
            foreach (var c in SafeCells)
            {
                var middle = new Vector2(c.x + 0.5f, c.y + 0.5f);
                float d = Vector2.Distance(middle, pos);
                if (d < dist) { dist = d; best = middle; }
            }
            leavingZone = frame;
            return Move((best - pos).normalized);
        }

        private bool Move(Vector2 dir)
        {
            input.Move = dir;
            nav.Reset();
            return true;
        }
    }
}
#endif
