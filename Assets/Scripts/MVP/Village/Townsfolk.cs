using System.Collections.Generic;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Obyvatel, který jen dotváří město: přechází mezi zastávkami, chvíli postojí a jde dál. Nikomu nepřekáží a nejde s ním mluvit.</summary>
    public class Townsfolk : MonoBehaviour
    {
        private const float MinSpeed = 0.9f, MaxSpeed = 1.5f, StepsPerTile = 5f, StepHeight = 0.07f, StepTilt = 3f, SidewaysSpread = 0.35f;

        private System.Random rng;
        private Vector2 origin, target;
        private Transform body;
        private SpriteRenderer sr;
        private int stop, before = -1;
        private float speed, wait, walked;
        private bool facesRight;

        /// <param name="origin">Levý dolní roh města ve světě.</param>
        /// <param name="facesRight">Zvíře nakreslené z boku se otáčí po směru chůze, lidé jsou zepředu.</param>
        public static Townsfolk Create(Sprite sprite, Vector2 origin, int stop, int seed, bool facesRight)
        {
            var go = new GameObject("Townsfolk");
            var f = go.AddComponent<Townsfolk>();
            f.rng = new System.Random(seed); // vlastní náhoda, ať město nemění seed výprav
            f.origin = origin; f.stop = stop; f.facesRight = facesRight;
            f.speed = Mathf.Lerp(MinSpeed, MaxSpeed, (float)f.rng.NextDouble());
            f.wait = (float)f.rng.NextDouble() * 2f;
            f.body = World.MakeSprite("Body", sprite, Vector3.zero, 0, go.transform).transform;
            f.body.localPosition = Vector3.up * (sprite.rect.height / 30f);
            f.sr = f.body.GetComponent<SpriteRenderer>();
            go.transform.position = f.target = f.Near(stop);
            go.AddComponent<YSort>();
            return f;
        }

        private Vector2 Near(int s) => origin + TownLayout.Stops[s] + new Vector2(((float)rng.NextDouble() - 0.5f) * SidewaysSpread * 2f, ((float)rng.NextDouble() - 0.5f) * SidewaysSpread);

        private void Update()
        {
            float rest = body.GetComponent<SpriteRenderer>().sprite.rect.height / 30f;
            if (wait > 0f)
            {
                wait -= Time.deltaTime;
                body.localPosition = Vector3.up * rest;
                body.localRotation = Quaternion.identity;
                if (wait <= 0f) ChooseNext();
                return;
            }
            Vector2 at = transform.position;
            var next = Vector2.MoveTowards(at, target, speed * Time.deltaTime);
            walked += (next - at).magnitude;
            if (facesRight && Mathf.Abs(target.x - at.x) > 0.05f) sr.flipX = target.x < at.x;
            transform.position = next;
            float step = Mathf.Sin(walked * StepsPerTile);
            body.localPosition = Vector3.up * (rest + Mathf.Abs(step) * StepHeight);
            body.localRotation = Quaternion.Euler(0, 0, step * StepTilt);
            if ((next - target).sqrMagnitude < 1e-4f) wait = rng.Next(3) == 0 ? 2f + (float)rng.NextDouble() * 4f : 0.05f;
        }

        private void ChooseNext()
        {
            var ways = new List<int>();
            foreach (var (a, b) in TownLayout.Ways)
            {
                if (a == stop && b != before) ways.Add(b);
                if (b == stop && a != before) ways.Add(a);
            }
            int to = ways.Count > 0 ? ways[rng.Next(ways.Count)] : before; // slepá ulice: zpátky
            before = stop;
            stop = to;
            target = Near(stop);
        }
    }

    /// <summary>Bublina nad hlavou dvojice, která si povídá: chvíli je u jednoho, chvíli u druhého.</summary>
    public class ChatBubble : MonoBehaviour
    {
        private const float ShowSeconds = 1.8f, PauseSeconds = 1.2f;
        private SpriteRenderer sr;
        private Vector3 left, right;
        private float t;

        public static void Create(Sprite sprite, Vector3 left, Vector3 right, float phase)
        {
            var b = World.MakeSprite("ChatBubble", sprite, left, 1600).AddComponent<ChatBubble>();
            b.sr = b.GetComponent<SpriteRenderer>(); b.left = left; b.right = right; b.t = phase;
        }

        private void Update()
        {
            t += Time.deltaTime;
            float turn = ShowSeconds + PauseSeconds, now = t % (turn * 2f);
            sr.enabled = now % turn < ShowSeconds;
            transform.position = now < turn ? left : right;
        }
    }

    /// <summary>Kouř z komína: pár obláčků, které stoupají, rostou a mizí.</summary>
    public class ChimneySmoke : MonoBehaviour
    {
        private const int Puffs = 4;
        private const float Life = 4f, Rise = 1.6f, Drift = 0.6f;
        private readonly SpriteRenderer[] puffs = new SpriteRenderer[Puffs];
        private float t;

        public static void Create(Sprite sprite, Vector2 at, int order, float phase)
        {
            var s = new GameObject("ChimneySmoke").AddComponent<ChimneySmoke>();
            s.transform.position = at;
            s.t = phase;
            for (int i = 0; i < Puffs; i++) s.puffs[i] = World.MakeSprite("Puff", sprite, Vector3.zero, order, s.transform).GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            t += Time.deltaTime;
            for (int i = 0; i < Puffs; i++)
            {
                float k = (t / Life + i / (float)Puffs) % 1f;
                puffs[i].transform.localPosition = new Vector3(Drift * k * k, Rise * k, 0);
                puffs[i].transform.localScale = Vector3.one * (World.SpriteScale * Mathf.Lerp(0.5f, 1.3f, k));
                puffs[i].color = new Color(1, 1, 1, Mathf.Sin(k * Mathf.PI) * 0.7f);
            }
        }
    }
}
