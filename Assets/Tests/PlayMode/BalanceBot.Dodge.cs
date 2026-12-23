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
        private const int ReactionFrames = 6;
        /// <summary>Kdo je rychlejší (krysa, pavouček), před tím se couvat nevyplatí (podíl rychlosti hráče).</summary>
        private const float KiteSpeed = 0.65f;

        private bool careful = true;
        private int leavingZone = -1;
        private readonly Dictionary<int, int> noticed = new Dictionary<int, int>();

        /// <summary>Všiml si už bot hrozby? Volá se každý snímek, kdy hrozba trvá.</summary>
        private bool Noticed(Component threat)
        {
            int id = threat.GetInstanceID();
            // hrozba, která mezitím zmizela, začíná znovu
            if (!noticed.TryGetValue(id, out int since) || seenLast[id] < frame - 1) noticed[id] = since = frame;
            seenLast[id] = frame;
            return frame - since >= ReactionFrames;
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
                if (e.Brain.IsWindingUp && !(e.Brain is GolemAI) && d < ContactRange(e) + 0.4f && Noticed(e) && !input.HoldAbility) { Escape(); return Move(FleeDir(pos, at)); }
                if (d < closest) { closest = d; close = e; }
            }
            if (!kite || close == null || closest >= (Ranged ? 3f : ContactRange(close) + 0.05f)) return false;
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
                return Move(z.IsLine ? SideStep(pos, pos - z.Direction) : FleeDir(pos, z.Center));
            }
            return false;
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
            if (ground == null || ground.IsSafe(pos) || !Noticed(ground)) return false;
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
