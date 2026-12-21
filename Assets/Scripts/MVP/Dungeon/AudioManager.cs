using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Zvuk hry: poslouchá <see cref="GameEvents"/> a přehraje klip z <see cref="GameConfig.audio"/> přes PlayOneShot,
    /// ale jen když je slot vyplněný (zatím jsou všechny prázdné, takže je zvuk potichu). Hudební smyčka běží ve vesnici
    /// a v kobce, když je vyplněný slot music. Jediný objekt, který přežije přepnutí scén. Žádné Find* ani Update.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private GameConfig config;
        private AudioSource sfx, music;
        private bool subscribed;

        /// <summary>
        /// Zajistí jediný AudioManager (vytvoří ho při prvním volání) a předá mu config. playMusic = ve scéně má hrát hudba
        /// (vesnice, kobka); v menu a intru ne, menu má vlastní hudbu ve scéně.
        /// </summary>
        public static AudioManager Ensure(GameConfig config, bool playMusic = false)
        {
            if (config == null) return null;
            if (Instance == null)
            {
                var go = new GameObject("AudioManager");
                if (Application.isPlaying) DontDestroyOnLoad(go);
                Instance = go.AddComponent<AudioManager>();
            }
            Instance.Init(config);
            Instance.SetMusic(playMusic);
            return Instance;
        }

        /// <summary>Nastaví config a přihlásí se k událostem. Opakované volání je bezpečné (neodebírá dvakrát).</summary>
        public void Init(GameConfig cfg)
        {
            config = cfg;
            if (sfx == null) sfx = MakeSource(false);
            if (music == null) music = MakeSource(true);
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
            s.loop = loop;
            s.spatialBlend = 0f; // 2D zvuk
            return s;
        }

        /// <summary>Spustí nebo zastaví hudební smyčku podle slotu music a toho, zda ji scéna chce.</summary>
        public void SetMusic(bool wanted)
        {
            if (music == null || config == null) return;
            var clip = config.audio != null ? config.audio.music : null;
            if (!wanted || clip == null) { if (music.isPlaying) music.Stop(); return; }
            music.volume = config.audio.musicVolume;
            if (music.clip != clip) { music.clip = clip; music.Stop(); }
            if (!music.isPlaying && Application.isPlaying) music.Play();
        }

        private void Play(AudioClip clip)
        {
            if (clip == null || sfx == null || config == null) return;
            sfx.PlayOneShot(clip, config.audio.sfxVolume);
        }

        private AudioSlots Slots => config != null ? config.audio : null;

        private void OnAttack() => Play(Slots?.attack);
        private void OnPlayerHurt(float dmg, string source) => Play(Slots?.playerHurt);
        private void OnEnemyHit(string id) => Play(Slots?.enemyHit);
        private void OnEnemyKilled(string id, int floor) => Play(Slots?.enemyDeath);
        private void OnPlayerDied(int floor, int room, Vector2 pos, string cause) => Play(Slots?.playerDeath);
        private void OnChestOpened(int floor) => Play(Slots?.chestOpen);
        private void OnWellSent(string item, int floor) => Play(Slots?.wellUse);
        private void OnWellCollected(string item) => Play(Slots?.wellUse);
        private void OnBossEngaged() => Play(Slots?.bossEngaged);
        private void OnBossDefeated(float seconds) => Play(Slots?.bossDefeated);
        private void OnLevelUp(string skill, int level) => Play(Slots?.levelUp);
    }
}
