using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Arcimág (Archmage), učitel mága: meteory, přitažení do středu arény a bariéra, kterou drží krystaly v rozích. Ve druhé fázi
    /// kouzlí tím, co umí jeho žák.
    /// </summary>
    public class ArchmageAI : MoveSetBoss
    {
        /// <summary>Při jakém podílu životů zvedne bariéru.</summary>
        private static readonly float[] BarrierAt = { 0.75f, 0.35f };
        private static readonly Color BarrierColor = new Color(0.45f, 0.6f, 1f, 0.45f);
        private const float CenterRadius = 2.3f, MeteorSpread = 2.6f;

        private readonly List<UrnObject> crystals = new List<UrnObject>();
        private SpriteRenderer barrier;
        private int raised;

        public IReadOnlyList<UrnObject> Crystals => crystals;
        public override bool Immune => crystals.Exists(c => c != null && c.CanBeHit);
        protected override string Greeting => Loc.T("Archmage: So you followed the map. I taught you one spell. It was never meant to be enough.");
        protected override string SecondPhaseText => Loc.T("Archmage: Shall I show you how your spells are really cast?");
        protected override string DefeatText => Loc.T("Archmage: The dark lord... promised me... eternity.");
        protected override int Moves => SecondPhase ? 3 : 2;

        protected override void OnInit()
        {
            base.OnInit();
            barrier = World.MakeSprite("Barrier", Body.Config.art.zone, transform.position + Vector3.up * 0.8f, 1500, transform, false).GetComponent<SpriteRenderer>();
            barrier.transform.localScale = Vector3.one * (2.6f / barrier.sprite.bounds.size.x / transform.lossyScale.x);
            barrier.color = BarrierColor;
            World.Glow(barrier);
            barrier.enabled = false;
        }

        protected override void Stance(float dt) => Ranged(dt, Body.Config.art.magicBolt);

        protected override void Always(float dt)
        {
            if (!Summoned && raised < BarrierAt.Length && !Immune && Body.Hp <= Body.MaxHp * BarrierAt[raised]) RaiseBarrier();
            barrier.enabled = Immune;
        }

        private void RaiseBarrier()
        {
            raised++;
            var spots = Arena != null ? new List<Vector2>(Arena.Floor.Rooms[0].AnchorPositions(RoomAnchorKind.Urn)) : new List<Vector2> { FreeSpot(2f), FreeSpot(2f) };
            foreach (var c in crystals) if (c != null) Destroy(c.gameObject);
            crystals.Clear();
            for (int i = 0; i < Def.Props && spots.Count > 0; i++)
            {
                int k = Body.Rng.Next(spots.Count);
                var c = UrnObject.Create(Body.Config.art.crystal, Body.Config.art.crystalBroken, spots[k], Def.UrnHp, OnCrystalBroken);
                c.Glowing = true;
                crystals.Add(c);
                if (Arena != null) ExitMarker.Create(Body.Config, Arena.Cam, c.transform, () => c.CanBeHit, new Color(0.6f, 0.75f, 1f), up: false, guide: true, lift: 1.3f);
                spots.RemoveAt(k);
            }
            GameSession.Say(Loc.T("A barrier! Break the crystals that feed it."));
        }

        private void OnCrystalBroken() { if (!Immune) GameSession.Say(Loc.T("The barrier falls!")); }

        public override float FilterDamage(float damage, Vector2 from, bool magic) => Immune ? 0f : damage;

        protected override IEnumerator<float> Move(int index)
        {
            Tint = Casting;
            switch (index)
            {
                case 0: return Meteors();
                case 1: return PullIn();
                default: return PupilsSpell();
            }
        }

        private IEnumerator<float> Meteors()
        {
            int count = Def.ZoneCount + (SecondPhase ? 2 : 0);
            for (int i = 0; i < count; i++)
            {
                // první a každý třetí míří přímo na hráče, ostatní kolem něj
                Vector2 at = PlayerPos;
                if (i % 3 != 0) at += (Vector2)(Quaternion.Euler(0, 0, Body.Rng.Next(360)) * Vector3.right) * (1.4f + (float)Body.Rng.NextDouble() * (MeteorSpread - 1.4f));
                DangerZone.Circle(Body, at, Def.ZoneRadius, Def.ZoneDelay, SpecialDamage);
                yield return 0.3f;
            }
            yield return 0.5f;
        }

        /// <summary>Nejdřív ukáže, kam to dopadne, pak tam hráče stáhne. Kdo hned vyběhne, stihne to.</summary>
        private IEnumerator<float> PullIn()
        {
            Vector2 center = Body.Bounds.center;
            DangerZone.Circle(Body, center, CenterRadius, 2.4f, SpecialDamage * 1.2f);
            yield return 0.7f;
            for (int i = 0; i < 2 && Vector2.Distance(PlayerPos, center) > 1f; i++)
            {
                Body.Player.Pull(center);
                yield return 0.26f;
            }
            yield return 1.2f;
        }

        /// <summary>Kouzla, která hráč umí; kdo žádné takové neumí, dostane ohnivou kouli.</summary>
        private IEnumerator<float> PupilsSpell()
        {
            var known = new List<AbilityId>();
            foreach (var id in new[] { AbilityId.Fireball, AbilityId.ChainLightning, AbilityId.IceTrap }) if (GameSession.Knows(id)) known.Add(id);
            switch (known.Count > 0 ? known[Body.Rng.Next(known.Count)] : AbilityId.Fireball)
            {
                case AbilityId.ChainLightning:
                    for (int i = 0; i < 3; i++)
                    {
                        DangerZone.Line(Body, Pos, Body.DirToPlayer, 12f, 0.45f, 0.75f, SpecialDamage);
                        yield return 0.55f;
                    }
                    break;
                case AbilityId.IceTrap:
                    for (int i = 0; i < 2; i++)
                    {
                        DangerZone.Circle(Body, PlayerPos, 1.9f, Def.ZoneDelay, SpecialDamage * 0.7f, hit => { if (hit) GameSession.Slow.Apply(); });
                        yield return 0.8f;
                    }
                    break;
                default:
                    for (int i = 0; i < 2; i++)
                    {
                        yield return 0.6f;
                        Fan(Body.Config.art.fireball, 3, 20f, 1f);
                    }
                    break;
            }
            yield return 0.4f;
        }

        protected override void CleanUp()
        {
            base.CleanUp();
            foreach (var c in crystals) if (c != null) Destroy(c.gameObject);
        }
    }
}
