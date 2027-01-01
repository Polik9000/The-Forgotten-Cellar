using System;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Sběrnice herních událostí (statická): jedno místo, kam hra hlásí, že se něco stalo, a odkud čtou playtest log
    /// (<see cref="PlaytestLogger"/>) a zvuk (<see cref="AudioManager"/>). Každou událost vyvolává přesně jedno místo v kódu:
    /// GameSession (běh výpravy, jídlo, studna, levely skillů), DungeonBootstrap (patra, schody, smrt, truhly),
    /// PlayerController (útok, zásah hráče), EnemyController (zásah a smrt nepřítele), BossBrain (boj s bossem) a mozky nepřátel
    /// (oživení, mimik, urna).
    /// Odběratelé se musí odhlásit (vypnutí, konec testu), události jsou statické a přežijí přepnutí scény.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Výprava začala (seed).</summary>
        public static event Action<int> RunStarted;
        /// <summary>Odložená výprava pokračuje (patro).</summary>
        public static event Action<int> RunResumed;
        /// <summary>Hráč vstoupil na patro (číslo patra, je to boss aréna).</summary>
        public static event Action<int, bool> FloorEntered;
        /// <summary>Hráč sestoupil po schodech (z jakého patra).</summary>
        public static event Action<int> Descended;
        /// <summary>Hráč se vrátil z kobky do vesnice po schodech nahoru (z jakého patra).</summary>
        public static event Action<int> ReturnedToVillage;
        /// <summary>Hráč zemřel: patro, id místnosti, pozice, příčina (Id nepřítele, "hunger", "poison", "unknown").</summary>
        public static event Action<int, int, Vector2, string> PlayerDied;
        /// <summary>Hráč snědl jídlo: id předmětu a výsledek ("ate", "poisoned").</summary>
        public static event Action<string, string> FoodEaten;
        /// <summary>Hráč vypil lektvar: id předmětu a skutečně doplněné HP.</summary>
        public static event Action<string, float> PotionUsed;
        /// <summary>Předmět poslán studnou nahoru: id předmětu a patro.</summary>
        public static event Action<string, int> WellSent;
        /// <summary>Předmět vyzvednut ze studny ve vesnici.</summary>
        public static event Action<string> WellCollected;
        /// <summary>Skill dostal nový level: název ("melee", "defense") a nový level.</summary>
        public static event Action<string, int> SkillLevelUp;
        /// <summary>Truhla se otevřela poprvé (patro).</summary>
        public static event Action<int> ChestOpened;
        /// <summary>Hráč zaútočil (i do prázdna).</summary>
        public static event Action PlayerAttacked;
        /// <summary>Hráč utržil poškození (po obraně): velikost a zdroj.</summary>
        public static event Action<float, string> PlayerHurt;
        /// <summary>Hráč zasáhl nepřítele (Id nepřítele).</summary>
        public static event Action<string> EnemyHit;
        /// <summary>Nepřítel padl (Id nepřítele, patro).</summary>
        public static event Action<string, int> EnemyKilled;
        /// <summary>Hráč použil schopnost (jméno AbilityId).</summary>
        public static event Action<string> AbilityUsed;
        /// <summary>Specialista naučil hráče schopnost (jméno AbilityId).</summary>
        public static event Action<string> AbilityLearned;
        /// <summary>Runotepec vložil runu: id předmětu a id runy.</summary>
        public static event Action<string, string> RuneInserted;
        /// <summary>Hrobník oživil kostlivce (Id oživeného).</summary>
        public static event Action<string> EnemyRevived;
        /// <summary>Truhla se ukázala být mimikem (patro).</summary>
        public static event Action<int> MimicRevealed;
        /// <summary>Boj s bossem začal.</summary>
        public static event Action BossEngaged;
        /// <summary>Kostěný rytíř se rozpadl, ale urnu má celou.</summary>
        public static event Action BossCollapsed;
        /// <summary>Kostěný rytíř se složil zpátky.</summary>
        public static event Action BossReassembled;
        /// <summary>Hráč rozbil urnu Kostěného rytíře.</summary>
        public static event Action UrnBroken;
        /// <summary>Boss dopadl po skoku.</summary>
        public static event Action BossLanded;
        /// <summary>Hráč získal nový úspěch.</summary>
        public static event Action AchievementEarned;
        public static void RaiseAchievementEarned() => AchievementEarned?.Invoke();
        public static void RaiseBossLanded() => BossLanded?.Invoke();
        /// <summary>Štít hráče: true = praskl, false = jen zastavil ránu.</summary>
        public static event Action<bool> ShieldStruck;
        public static void RaiseShieldStruck(bool broke) => ShieldStruck?.Invoke(broke);
        /// <summary>Boss padl (délka boje v sekundách).</summary>
        public static event Action<float> BossDefeated;

        /// <summary>Hráč našel deník (jeho id).</summary>
        public static event Action<string> DiaryFound;
        public static void RaiseDiaryFound(string id) => DiaryFound?.Invoke(id);

        public static void RaiseAbilityUsed(string id) => AbilityUsed?.Invoke(id);
        public static void RaiseAbilityLearned(string id) => AbilityLearned?.Invoke(id);
        public static void RaiseRunStarted(int seed) => RunStarted?.Invoke(seed);
        public static void RaiseRunResumed(int floor) => RunResumed?.Invoke(floor);
        public static void RaiseFloorEntered(int floor, bool bossArena) => FloorEntered?.Invoke(floor, bossArena);
        public static void RaiseDescended(int fromFloor) => Descended?.Invoke(fromFloor);
        /// <summary>Hráč vyšel po schodech nahoru na útěkové patro.</summary>
        public static event Action Climbed;
        /// <summary>Postavilo se útěkové patro: patro, kde se hráč otočil, patro, podle kterého je mapa, a krok útěku.</summary>
        public static event Action<int, int, int> EscapeFloorEntered;
        public static void RaiseClimbed() => Climbed?.Invoke();
        public static void RaiseEscapeFloorEntered(int turnedFloor, int mapFloor, int step) => EscapeFloorEntered?.Invoke(turnedFloor, mapFloor, step);
        public static void RaiseReturnedToVillage(int floor) => ReturnedToVillage?.Invoke(floor);
        public static void RaisePlayerDied(int floor, int roomId, Vector2 position, string cause) => PlayerDied?.Invoke(floor, roomId, position, cause);
        public static void RaiseFoodEaten(string itemId, string result) => FoodEaten?.Invoke(itemId, result);
        public static void RaisePotionUsed(string itemId, float heal) => PotionUsed?.Invoke(itemId, heal);
        public static void RaiseWellSent(string itemId, int floor) => WellSent?.Invoke(itemId, floor);
        public static void RaiseWellCollected(string itemId) => WellCollected?.Invoke(itemId);
        public static void RaiseSkillLevelUp(string skill, int level) => SkillLevelUp?.Invoke(skill, level);
        public static void RaiseChestOpened(int floor) => ChestOpened?.Invoke(floor);
        public static void RaisePlayerAttacked() => PlayerAttacked?.Invoke();
        public static void RaisePlayerHurt(float dmg, string source) => PlayerHurt?.Invoke(dmg, source);
        public static void RaiseEnemyHit(string enemyId) => EnemyHit?.Invoke(enemyId);
        public static void RaiseEnemyKilled(string enemyId, int floor) => EnemyKilled?.Invoke(enemyId, floor);
        public static void RaiseRuneInserted(string itemId, string runeId) => RuneInserted?.Invoke(itemId, runeId);
        public static void RaiseEnemyRevived(string enemyId) => EnemyRevived?.Invoke(enemyId);
        public static void RaiseMimicRevealed(int floor) => MimicRevealed?.Invoke(floor);
        public static void RaiseBossEngaged() => BossEngaged?.Invoke();
        public static void RaiseBossCollapsed() => BossCollapsed?.Invoke();
        public static void RaiseBossReassembled() => BossReassembled?.Invoke();
        public static void RaiseUrnBroken() => UrnBroken?.Invoke();
        public static void RaiseBossDefeated(float fightSeconds) => BossDefeated?.Invoke(fightSeconds);
    }
}
