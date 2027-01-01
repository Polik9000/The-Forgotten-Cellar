using UnityEngine;

namespace TFC.Game
{
    /// <summary>Kde hráč je: podle toho se mísí vrstvy hudby (čísla v AudioSlots).</summary>
    public enum MusicMood { Menu, Story, Village, Dungeon, Boss }

    /// <summary>
    /// Zvuk hry: poslouchá <see cref="GameEvents"/> a přehraje klip z <see cref="GameConfig.audio"/> přes PlayOneShot,
    /// ale jen když je slot vyplněný. Zvuky jsou v Assets/Zvuky ze skriptu tools/audio/sfx.js. Hudba má dvě vrstvy
    /// (základ a melodii), které běží od menu pořád spolu a jen se mezi nimi přelévá hlasitost. Jediný objekt, který přežije přepnutí scén.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private GameConfig config;
        private AudioSource sfx, music, melody;
        private Vector2 mix;
        private bool subscribed;
        private const float SameSoundGap = 0.05f, PitchSpread = 0.05f;
        private readonly System.Collections.Generic.Dictionary<AudioClip, float> lastPlayed = new System.Collections.Generic.Dictionary<AudioClip, float>();

        /// <summary>
        /// Zajistí jediný AudioManager (vytvoří ho při prvním volání), předá mu config a řekne, v jaké náladě má hrát hudba.
        /// </summary>
        public static AudioManager Ensure(GameConfig config, MusicMood mood)
        {
            if (config == null) return null;
            if (Instance == null)
            {
                var go = new GameObject("AudioManager");
                if (Application.isPlaying) DontDestroyOnLoad(go);
                Instance = go.AddComponent<AudioManager>();
            }
            Instance.Init(config);
            Instance.SetMusic(mood);
            return Instance;
        }

        /// <summary>Nastaví config a přihlásí se k událostem. Opakované volání je bezpečné (neodebírá dvakrát).</summary>
        public void Init(GameConfig cfg)
        {
            config = cfg;
            if (sfx == null) sfx = MakeSource(false);
            if (music == null) { music = MakeSource(true); melody = MakeSource(true); }
            if (subscribed) return;
            subscribed = true;
            GameEvents.PlayerAttacked += OnAttack;
            GameEvents.PlayerHurt += OnPlayerHurt;
            GameEvents.EnemyHit += OnEnemyHit;
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.PlayerDied += OnPlayerDied;
            GameEvents.ChestOpened += OnChestOpened;
            GameEvents.WellSent += OnWellSent;
            GameEvents.WellCollected += OnWellCollected;
            GameEvents.BossEngaged += OnBossEngaged;
            GameEvents.BossDefeated += OnBossDefeated;
            GameEvents.SkillLevelUp += OnLevelUp;
            GameEvents.AchievementEarned += OnAchievement;
            GameEvents.AbilityUsed += OnAbility;
            GameEvents.AbilityLearned += OnLearned;
            GameEvents.RuneInserted += OnRune;
            GameEvents.FoodEaten += OnFood;
            GameEvents.PotionUsed += OnPotion;
            GameEvents.Descended += OnStairs;
            GameEvents.Climbed += OnClimbed;
            GameEvents.ReturnedToVillage += OnStairs;
            GameEvents.UrnBroken += OnUrnBroken;
            GameEvents.BossLanded += OnBossLanded;
            GameEvents.ShieldStruck += OnShield;
            GameEvents.BossCollapsed += OnBossCollapsed;
            GameEvents.DiaryFound += OnDiary;
        }

        /// <summary>Odhlásí se od událostí (i bez Unity callbacku OnDestroy, např. v EditMode testu).</summary>
        public void Shutdown()
        {
            if (!subscribed) return;
            subscribed = false;
            GameEvents.PlayerAttacked -= OnAttack;
            GameEvents.PlayerHurt -= OnPlayerHurt;
            GameEvents.EnemyHit -= OnEnemyHit;
            GameEvents.EnemyKilled -= OnEnemyKilled;
            GameEvents.PlayerDied -= OnPlayerDied;
            GameEvents.ChestOpened -= OnChestOpened;
            GameEvents.WellSent -= OnWellSent;
            GameEvents.WellCollected -= OnWellCollected;
            GameEvents.BossEngaged -= OnBossEngaged;
            GameEvents.BossDefeated -= OnBossDefeated;
            GameEvents.SkillLevelUp -= OnLevelUp;
            GameEvents.AchievementEarned -= OnAchievement;
            GameEvents.AbilityUsed -= OnAbility;
            GameEvents.AbilityLearned -= OnLearned;
            GameEvents.RuneInserted -= OnRune;
            GameEvents.FoodEaten -= OnFood;
            GameEvents.PotionUsed -= OnPotion;
            GameEvents.Descended -= OnStairs;
            GameEvents.Climbed -= OnClimbed;
            GameEvents.ReturnedToVillage -= OnStairs;
            GameEvents.UrnBroken -= OnUrnBroken;
            GameEvents.BossLanded -= OnBossLanded;
            GameEvents.ShieldStruck -= OnShield;
            GameEvents.BossCollapsed -= OnBossCollapsed;
            GameEvents.DiaryFound -= OnDiary;
        }

        private void OnDestroy()
        {
            Shutdown();
            if (Instance == this) Instance = null;
        }

        private AudioSource MakeSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
#if UNITY_EDITOR
            // Při tichém testování necháme zvuky doběhnout. Pauza posluchače
            // by časem zaplnila všechny zvukové kanály a posuvník mění hlasitost.
            if (Application.isBatchMode && System.Environment.GetEnvironmentVariable("TFC_SILENT") == "1")
                s.mute = true;
#endif
            s.loop = loop;
            s.spatialBlend = 0f; // 2D zvuk
            return s;
        }

        public MusicMood Mood { get; private set; }
        /// <summary>Jak je teď slyšet základ (x) a melodie (y).</summary>
        public Vector2 Mix => mix;

        /// <summary>Změní náladu. Hudba hraje dál od stejného místa, jen se během pár sekund přelije hlasitost vrstev.</summary>
        public void SetMusic(MusicMood mood)
        {
            Mood = mood;
            if (music == null || config == null || config.audio == null || config.audio.music == null || music.isPlaying || !Application.isPlaying) return;
            music.clip = config.audio.music;
            melody.clip = config.audio.musicMelody;
            music.volume = melody.volume = 0f; // první tóny se rozezní postupně
            // společný začátek na vzorek přesně, jinak by se vrstvy rozešly
            double start = AudioSettings.dspTime + 0.1;
            music.PlayScheduled(start);
            if (melody.clip != null) melody.PlayScheduled(start);
        }

        private void Update()
        {
            if (music == null || config == null || config.audio == null) return;
            // unscaled: hudba se přelévá i v pauze
            float step = Time.unscaledDeltaTime / Mathf.Max(0.01f, config.audio.musicFade);
            var target = config.audio.MixFor(Mood);
            mix = new Vector2(Mathf.MoveTowards(mix.x, target.x, step), Mathf.MoveTowards(mix.y, target.y, step));
            music.volume = mix.x * config.audio.musicVolume;
            melody.volume = mix.y * config.audio.musicVolume;
        }

        private void Play(AudioClip clip)
        {
            if (clip == null || sfx == null || config == null) return;
            // rána, která zasáhne pět nepřátel najednou, nesmí být pětkrát hlasitější
            if (lastPlayed.TryGetValue(clip, out float at) && Time.unscaledTime - at < SameSoundGap && Time.unscaledTime >= at) return;
            lastPlayed[clip] = Time.unscaledTime;
            sfx.pitch = Random.Range(1f - PitchSpread, 1f + PitchSpread);
            sfx.PlayOneShot(clip, config.audio.sfxVolume);
        }

        private AudioSlots Slots => config != null ? config.audio : null;

        private void OnAttack() => Play(Slots?.attack);
        private void OnPlayerHurt(float dmg, string source) => Play(Slots?.playerHurt);
        private void OnEnemyHit(string id) => Play(Slots?.enemyHit);
        private void OnEnemyKilled(string id, int floor) => Play(Slots?.enemyDeath);
        private void OnAchievement() => OnLevelUp("", 0);
        private void OnPlayerDied(int floor, int room, Vector2 pos, string cause) { Play(Slots?.playerDeath); SetMusic(MusicMood.Dungeon); }
        private void OnChestOpened(int floor) => Play(Slots?.chestOpen);
        private void OnWellSent(string item, int floor) => Play(Slots?.wellUse);
        private void OnWellCollected(string item) => Play(Slots?.wellUse);
        private void OnBossEngaged() { Play(Slots?.bossEngaged); SetMusic(MusicMood.Boss); }
        private void OnBossDefeated(float seconds) { Play(Slots?.bossDefeated); SetMusic(MusicMood.Dungeon); }
        private void OnLevelUp(string skill, int level) => Play(Slots?.levelUp);
        private void OnAbility(string id) => Play(Slots?.ability);
        private void OnLearned(string id) => Play(Slots?.learn);
        private void OnRune(string item, string rune) => Play(Slots?.learn);
        private void OnFood(string item, string result) => Play(Slots?.eat);
        private void OnPotion(string item, float heal) => Play(Slots?.drink);
        private void OnStairs(int floor) => Play(Slots?.stairs);
        private void OnClimbed() => OnStairs(0);
        private void OnUrnBroken() => Play(Slots?.shatter);
        private void OnBossLanded() => Play(Slots?.enemyDeath);
        private void OnShield(bool broke) => Play(broke ? Slots?.shatter : Slots?.enemyHit);
        private void OnBossCollapsed() => Play(Slots?.shatter);
        private void OnDiary(string id) => Play(Slots?.diary);
    }
}
