using System;
using System.Linq;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Stav hry, který přežije přepnutí scén (statický držák GameState a spol.).</summary>
    public static class GameSession
    {
        public static GameConfig Config { get; private set; }
        public static GameState State { get; private set; }
        public static Shop Shop { get; private set; }
        public static Runesmith Runesmith { get; private set; }
        public static Village Village { get; private set; }
        public static DifficultyRules Difficulty { get; private set; } = DifficultyRules.Neutral;
        public static RuneRules RuneRules { get; private set; }
        public static HungerMeter Hunger { get; private set; }
        public static PlayerStats Stats { get; private set; }
        /// <summary>Za koho se hraje.</summary>
        public static PlayerDefinition Character { get; private set; }
        public static PoisonStatus Poison { get; private set; }
        public static SlowStatus Slow { get; private set; }
        public static System.Random Rng { get; private set; }
        public static float PlayerHp { get; set; }
        /// <summary>Otevřené okno (obchod, inventář, truhla, studna): hráč se nehýbe.</summary>
        public static bool UiOpen
        {
            get => uiOpen;
            set { if (uiOpen && !value) uiClosedFrame = Time.frameCount; uiOpen = value; }
        }
        private static bool uiOpen;
        private static int uiClosedFrame = -1;
        /// <summary>
        /// Hráč neposlouchá klávesy: okno je otevřené, nebo se zavřelo v tomhle snímku. Bez toho by stejné stisknutí E, F nebo Tab
        /// okno zavřelo a hned zase něco otevřelo, podle toho, která komponenta má Update dřív.
        /// </summary>
        public static bool UiBlocksInput => uiOpen || uiClosedFrame == Time.frameCount;
        /// <summary>Seed další výpravy (0 = náhodný). Test/bot ho nastaví kvůli opakovatelnosti.</summary>
        public static int NextRunSeed { get; set; }

        public static event Action<string> Message;
        public static string LastMessage { get; private set; } = "";
        public static float LastMessageTime { get; private set; } = -100f;

        /// <summary>Co říká postava (učitel, pán zla): zobrazí se dole v rámečku a déle než obyčejná hláška.</summary>
        public static string LastSpeech { get; private set; } = "";
        public static float LastSpeechTime { get; private set; } = -100f;
        public static void Speak(string text) { LastSpeech = text; LastSpeechTime = Time.unscaledTime; }

        public static void Say(string text)
        {
            LastMessage = text;
            LastMessageTime = Time.unscaledTime;
            Message?.Invoke(text);
        }

        /// <summary>
        /// Prohlídka hry: hráči nic neubere životy (nepřátelé, pasti, hlad, jed). Zapíná ji jen zvláštní build
        /// (BuildTools.BuildNoDamage, symbol TFC_NO_DAMAGE), v normální hře je vždy vypnutá.
        /// </summary>
        public static bool NoDamage { get; set; } =
#if TFC_NO_DAMAGE
            true;
#else
            false;
#endif

        /// <summary>
        /// Soubor s uloženou hrou. null = neukládat a nenačítat (bot, PlayMode testy), aby se nepřepsal hráčův save.
        /// Výchozí je Application.persistentDataPath/save.json.
        /// </summary>
        public static SaveFile Saves
        {
            get { if (!savesSet) { saves = SaveFile.AtDefaultPath(); savesSet = true; } return saves; }
            set { saves = value; savesSet = true; }
        }
        private static SaveFile saves;
        private static bool savesSet;
        private static SaveFile savedBeforePractice;
        public static bool PracticePreview { get; private set; }

        public static void BeginPracticePreview(GameConfig config)
        {
            if (PracticePreview) return;
            savedBeforePractice = Saves;
            Saves = null;
            PracticePreview = true;
            NewGame(config, config.characters[0], config.difficulty.Preset(Core.Difficulty.Medium), offerPractice: true);
        }

        public static void RestoreSaveAfterPractice()
        {
            if (!PracticePreview) return;
            // V menu se při ukončení hry ukládá State. Cvičná postava nesmí přepsat skutečnou výpravu.
            State = null;
            PracticePreview = false;
            Saves = savedBeforePractice;
            savedBeforePractice = null;
        }

        /// <summary>Akce, po kterých se ukládá (TODO 13). Zapisuje do <see cref="Saves"/>.</summary>
        public static AutoSave AutoSave { get; } = new AutoSave(WriteSave);
        /// <summary>Důvod posledního úspěšného uložení (pro testy a ladění).</summary>
        public static SaveReason? LastSave { get; private set; }

        private static void WriteSave(GameState state, SaveReason reason)
        {
            var file = Saves;
            if (file == null) return;
            try
            {
                if (state == State) RememberRun();
                file.Write(state);
                LastSave = reason;
            }
            catch (Exception e)
            {
                // chyba disku nesmí shodit hru; stav zůstane v paměti a uloží se při další akci
                Debug.LogWarning("[Save] " + reason + " se nepodařilo uložit: " + e.Message);
            }
        }

        public static bool HasSave => Saves != null && Saves.Exists;

        /// <summary>
        /// Připraví stav pro scénu. Když už stav běží, nic nedělá. Bez stavu (scéna spuštěná přímo v editoru, ne z menu)
        /// načte uloženou hru jako Continue, jinak začne novou. forceNew = vždy nová hra (bot).
        /// </summary>
        public static void Init(GameConfig config, bool forceNew = false)
        {
            if (!forceNew && State != null && Config == config) return;
            if (forceNew) { NewGame(config); return; }
            try { Continue(config); }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
            {
                // scéna spuštěná přímo v editoru a save drží jiný program: hrát bez ukládání, ať se nepřepíše
                Debug.LogWarning("[Save] save nejde přečíst, hraje se bez ukládání: " + e.Message);
                Saves = null;
                NewGame(config);
            }
        }

        /// <summary>
        /// New Game v menu: nový stav (počáteční mince a výbava postavy) a hned se uloží, intro ještě neviděno.
        /// Bez vybrané postavy (testy, scéna spuštěná přímo v editoru) platí výchozí.
        /// </summary>
        public static void NewGame(GameConfig config, PlayerDefinition character = null, Difficulty difficulty = Core.Difficulty.Medium) =>
            NewGame(config, character, config.difficulty.Preset(difficulty));

        public static void NewGame(GameConfig config, PlayerDefinition character, TuningChoice tuning, bool offerPractice = false)
        {
            if (character == null) character = config.characters[0];
            var state = GameSetup.NewGame(config.skills.CreateSkillSet(), config.startingCoins, character.StartingItems.ToArray<IItem>());
            state.CharacterId = character.Id;
            state.PracticePending = offerPractice;
            state.SetTuning(tuning);
            foreach (var a in character.StartingAbilities) state.Abilities.Learn(a);
            SetState(config, state);
            AutoSave.Save(State, SaveReason.NewGame);
            ArrivesHome = false;
        }

        /// <summary>
        /// Continue v menu: načte uloženou hru. Rozehraná výprava pokračuje tam, kde hráč skončil.
        /// Vrací false, když save chybí nebo je nečitelný; pak začne nová hra. Zamčený soubor vyhodí výjimku a nic se nezmění.
        /// </summary>
        public static bool Continue(GameConfig config)
        {
            bool loaded = false;
            GameState state = null;
            System.Collections.Generic.List<IItem> lost = null;
            if (HasSave) state = Saves.Load(config.catalog, config.skills, out loaded, out lost, config.Plan());
            if (!loaded)
            {
                if (HasSave) Saves.KeepUnreadable();
                NewGame(config);
                return false;
            }
            SetState(config, state);
            ArrivesHome = true;
            if (State.Suspended != null) Resume();
            // bez vysvětlení by to vypadalo, že hra věci z kobky prostě ztratila
            if (lost != null) Say(lost.Count > 0
                ? Loc.T("You quit during a run, so your loot stayed in the cellar.")
                : Loc.T("You quit during a run. The ring pulled you back home."));
            return true;
        }

        /// <summary>Stav rozehraného patra. Dodává ho scéna kobky, dokud stojí; null = patro teprve začíná nebo žádné není.</summary>
        public static Func<FloorProgress> FloorSnapshot { get; set; }

        /// <summary>Doplní do stavu, kde hráč ve výpravě právě je. V menu po odchodu z kobky zůstane poslední známý stav.</summary>
        private static void RememberRun()
        {
            if (!State.IsOnRun) { State.Suspended = null; return; }
            var progress = FloorSnapshot?.Invoke();
            if (progress != null || State.Suspended == null || State.Suspended.Floor != State.Run.Floor || State.Suspended.EscapeStep != State.Run.EscapeStep)
                State.Suspended = new SuspendedRun(State.Run.Floor, PlayerHp, Hunger.Value, Mana.Value, progress, State.Run.EscapeStep);
        }

        private static FloorProgress unfinished;
        /// <summary>Rozehrané patro z uložené hry. Vydá se jen jednou, další patro už začíná od schodů.</summary>
        public static FloorProgress TakeUnfinishedFloor()
        {
            var p = unfinished;
            unfinished = null;
            return p;
        }

        /// <summary>Pokračování rozehrané výpravy: životy, hlad a mana hned, patro si vyzvedne scéna kobky.</summary>
        private static void Resume()
        {
            var at = State.Suspended;
            PlayerHp = Mathf.Min(StartHp, at.Hp);
            Hunger.Restore(at.Hunger);
            if (at.Mana >= 0) Mana.Restore(at.Mana);
            unfinished = at.Progress;
            if (unfinished != null)
            {
                StolenItem = ItemCode.Decode(unfinished.stolen, Config.catalog.Find);
                StolenBy = unfinished.stolenBy;
                returning = StolenItem != null && (StolenBy == 0 || unfinished.returningStolen);
                Poison.Restore(unfinished.poison);
                Slow.Restore(unfinished.slow);
                curse = unfinished.curse;
            }
            Say(State.Run.IsEscaping ? Loc.T("You are back. The escape is not over yet.") : Loc.F("You are back on floor {0}.", State.Run.Floor));
            GameEvents.RaiseRunResumed(State.Run.Floor);
        }

        /// <summary>Kolik truhel za sebou nedalo jídlo.</summary>
        private static int chestsWithoutFood;

        /// <summary>Co má truhla vynechat nebo naopak určitě dát podle toho, co hráč nese.</summary>
        public static ChestNeed ChestNeed()
        {
            int food = 0, potions = 0;
            foreach (var it in State.Inventory.AllItems())
            {
                if (it.Origin != ItemOrigin.Dungeon) continue;
                if (it.Type == ItemType.Food) food += it.Nutrition;
                if (it.HealAmount > 0) potions++;
            }
            return new ChestNeed(food >= Config.hunger.EnoughFood, potions >= Config.hunger.EnoughPotions, chestsWithoutFood >= Config.hunger.ChestsWithoutFood);
        }

        public static void ChestRolled(System.Collections.Generic.IReadOnlyList<IItem> items)
        {
            chestsWithoutFood++;
            foreach (var it in items) if (it.Type == ItemType.Food) chestsWithoutFood = 0;
        }

        private static void SetState(GameConfig config, GameState state)
        {
            chestsWithoutFood = 0;
            LastMessage = LastSpeech = "";
            LastMessageTime = LastSpeechTime = -100f;
            Config = config;
            State = state;
            if (state.Values == null) state.Values = config.difficulty.Rules(state.Difficulty, state.Variant);
            ApplyRules();
            RuneRules = config.runes.CreateRules();
            Hunger = config.hunger.Create();
            Poison = config.status.CreatePoison();
            Slow = config.status.CreateWebSlow();
            curse = 0f;
            unfinished = null;
            StolenItem = null;
            StolenBy = 0;
            returning = false;
            Character = config.CharacterFor(State.CharacterId);
            Stats = new PlayerStats(Character.MaxHp, State.Inventory, State.Skills, Character.BaseDefense, RuneRules);
            Stats.WeaponCare = 1f + Village.Effect(State, Repair.Workshop);
            Stats.Sharpness = weapon => 1f + PrepPower(RunPreps.For(weapon));
            Rng = new System.Random(NextRunSeed != 0 ? NextRunSeed : Environment.TickCount);
            PlayerHp = Stats.MaxHp;
            // uložená hra z doby před schopnostmi: co třída umí od začátku, se doplní
            foreach (var a in Character.StartingAbilities) State.Abilities.Learn(a);
            Mana = new ManaPool(MaxMana);
            UiOpen = false;
            if (!quitHooked)
            {
                quitHooked = true;
                // Odchod ze hry (i konec Play módu v editoru): uložit i s rozehraným patrem.
                Application.quitting += () => { if (State != null) AutoSave.Save(State, SaveReason.Quit); };
            }
        }
        private static bool quitHooked;

        /// <summary>Všechno, co se z čísel obtížnosti staví dopředu.</summary>
        private static void ApplyRules()
        {
            var r = Difficulty = State.Values;
            Config.difficulty.ApplyScaling(r);
            Village = Config.village.Create(r.Prices, r.UpgradePower);
            Village.Sensitivity = r.Suspicion;
            Shop = Config.shop.CreateShop(Village);
            Shop.PriceMultiplier = r.Prices;
            Shop.CoinGain = r.CoinGain;
            Shop.OwnWeapon = Config.CharacterFor(State.CharacterId).Weapon;
            Runesmith = new Runesmith(DifficultyRules.Amount(Config.runes.InsertPrice, r.Prices), DifficultyRules.Amount(Config.runes.ExtractPrice, r.Prices), Config.catalog.Find);
            State.Skills.Power = r.UpgradePower;
            LootScaling.Multiplier = r.LootPower;
        }

        /// <summary>
        /// Změní čísla rozehrané hry (okno ladění, bot). Životy už stojících nepřátel zůstanou, noví je dostanou podle nových čísel.
        /// Neukládá, na to je <see cref="SaveTuning"/>.
        /// </summary>
        public static void SetTuning(TuningChoice tuning)
        {
            State.SetTuning(tuning);
            ApplyRules();
            Stats.WeaponCare = 1f + Village.Effect(State, Repair.Workshop);
            Mana.SetMax(MaxMana);
            PlayerHp = Mathf.Min(PlayerHp, StartHp);
        }
        public static void SetTuning(DifficultyRules values) => SetTuning(TuningChoice.Own(values));

        /// <summary>
        /// Klik v okně ladění: životy a mana se počítají z toho, co hráč měl při otevření okna, ne z předchozího kliku. Jinak by
        /// snížení a vrácení maxima životy natrvalo ubralo a zvýšení maxima many ji zadarmo doplnilo.
        /// </summary>
        public static void SetTuning(TuningChoice tuning, float keptHp, float keptMana)
        {
            SetTuning(tuning);
            PlayerHp = Mathf.Min(keptHp, StartHp);
            Mana.Restore(keptMana);
        }
        /// <summary>S kolika životy výprava začíná: vyspaný v opravené posteli a s požehnáním jich má víc než maximum.</summary>
        private static float StartHp => Stats.MaxHp + Village.Effect(State, Repair.Bed) + PrepPower(RunPrep.Blessing);
        public static void SaveTuning() => AutoSave.Save(State, SaveReason.SettingsChanged);

        public static string ExportSettings() =>
            SettingsReport.Build(State.Tuning, Config.difficulty.Rules(State.Difficulty, State.Variant), Application.version, State);

        /// <summary>Prsten po smrti bosse vrátí část životů a many. false = podle nastavení nic.</summary>
        public static bool RingHeal()
        {
            float part = Difficulty.RingHeal;
            if (part <= 0) return false;
            PlayerHp = Mathf.Max(PlayerHp, Mathf.Min(Stats.MaxHp, PlayerHp + Stats.MaxHp * part));
            Mana.Restore(Mathf.Min(Mana.Max, Mana.Value + Mana.Max * part));
            return true;
        }

        public static int PriceOf(AbilityDefinition ability) => DifficultyRules.Amount(ability.Price, Difficulty.Prices);

        /// <summary>Kde hráč ve vesnici stojí na začátku: po nové hře přichází po cestě, jinak (návrat, smrt, Continue) je doma.</summary>
        public static bool ArrivesHome { get; private set; }

        public static void StartRun()
        {
            if (State.Quest.Active && State.Quest.run <= State.Log.Runs) State.Quest.Clear();
            ArrivesHome = true;
            int seed = NextRunSeed != 0 ? NextRunSeed : Rng.Next(1, int.MaxValue);
            AutoSave.StartRun(State, seed, Config.Plan());
            State.Story.Reach(1);
            Hunger.Refill();
            Mana.Refill();
            Poison = Config.status.CreatePoison();
            Slow = Config.status.CreateWebSlow();
            // vyspaný hráč má na začátku o něco víc životů, než kolik se dá doléčit
            PlayerHp = StartHp;
            if (State.Village.Ambushed) PlayerHp *= 1f - Village.Rules.AttackDamage;
            State.Village.Ambushed = false;
            GameEvents.RaiseRunStarted(seed);
        }

        /// <param name="onFoot">Hráč vyšel po schodech. Nouzový návrat (výprava nešla načíst) úspěchy nedává.</param>
        public static void ReturnToVillage(bool onFoot = false)
        {
            int floor = State.IsOnRun ? State.Run.Floor : 0; // Run se při návratu zahodí
            bool wasOnRun = State.IsOnRun;
            bool barely = wasOnRun && PlayerHp > 0f && PlayerHp < Stats.MaxHp * 0.1f;
            Speak(""); // poslední věta z kobky nesmí viset doma
            if (State.Quest.Active && (!onFoot || !QuestReady(State.Quest.id))) State.Quest.Clear();
            if (onFoot) DeliverTrophies();
            AutoSave.ReturnToVillage(State, Hunger, Arrive);
            PlayerHp = Stats.MaxHp;
            ClearStatuses();
            if (!wasOnRun) return;
            GameEvents.RaiseReturnedToVillage(floor);
            if (!onFoot) return;
            Achievements.Grant(AchievementId.HomeAlive);
            if (barely) Achievements.Grant(AchievementId.ByAHair);
        }

        /// <summary>Doma jed ani pavučina nepůsobí (vesnice je netiká), proto se po návratu a smrti zruší.</summary>
        public static void ClearStatuses()
        {
            StolenItem = null;
            StolenBy = 0;
            returning = false;
            curse = 0f;
            Poison = Config.status.CreatePoison();
            Slow = Config.status.CreateWebSlow();
        }

        /// <summary>Smrt podle A3 (věci z kobky zmizí) a uložení. Přenos do vesnice dělá volající.</summary>
        /// <summary>Věc, kterou hráči sebral šéf cechu. Vrátí se zásahem, smrtí zloděje i hráče.</summary>
        public static IItem StolenItem { get; private set; }
        public static int StolenBy { get; private set; }
        public static bool ReturningStolen => returning;
        private static bool returning;

        /// <summary>Sebere náhodnou věc z batohu nebo hotbaru, zbraň v ruce ne. Null = není co.</summary>
        public static IItem Steal(System.Random rng, int carrier = 0)
        {
            if (StolenItem != null) return null;
            var inv = State.Inventory;
            var slots = new System.Collections.Generic.List<SlotRef>();
            for (int i = 0; i < Inventory.BackpackSize; i++) if (inv.Get(SlotRef.Backpack(i)) != null) slots.Add(SlotRef.Backpack(i));
            for (int i = 0; i < Inventory.HotbarSize; i++)
            {
                var it = inv.Get(SlotRef.Hotbar(i));
                if (it != null && it != inv.HeldWeapon) slots.Add(SlotRef.Hotbar(i));
            }
            if (slots.Count == 0) return null;
            returning = false;
            StolenItem = inv.Remove(slots[rng.Next(slots.Count)]);
            StolenBy = carrier;
            if (PlaytestLogger.Installed) PlaytestLogger.Detail("dungeon_theft", "item=" + ItemCode.Encode(StolenItem));
            return StolenItem;
        }

        /// <summary>Vrátí ukradenou věc. Když pro ni není místo, zkouší to dál, dokud se neuvolní.</summary>
        public static void ReturnStolen()
        {
            if (StolenItem == null) return;
            returning = true;
            RetryReturn();
            if (StolenItem != null) Say(Loc.T("Make room in your backpack to get your item back."));
        }

        public static void RetryReturn()
        {
            if (!returning || StolenItem == null || !State.Inventory.TryTake(StolenItem)) return;
            Say(Loc.F("You got back: {0}", Name(StolenItem)));
            StolenItem = null;
            StolenBy = 0;
            returning = false;
        }

        public static System.Collections.Generic.List<IItem> Die(string cause = null)
        {
            State.Quest.Clear();
            if (State.IsOnRun) State.Log.Died(State.Run.Floor, cause);
            ReturnStolen(); // dřív, než se rozhodne, co po smrti zůstane
            var lost = AutoSave.Die(State, Hunger, () => { Village.OnDeath(State); RestockRune(); });
            if (PlaytestLogger.Installed)
                foreach (var item in lost) PlaytestLogger.Detail("death_lost", "item=" + ItemCode.Encode(item));
            PlayerHp = Stats.MaxHp;
            ClearStatuses();
            return lost;
        }

        /// <summary>Schody dolů (uloží). Vrací false na posledním patře a u živého bosse.</summary>
        public static bool Descend()
        {
            if (!AutoSave.Descend(State)) return false;
            if (StolenBy > 0 && !returning) { StolenItem = null; StolenBy = 0; }
            Speak("");
            State.Story.Reach(State.Run.Floor);
            return true;
        }

        /// <summary>
        /// Schody nahoru hlouběji než na prvním patře (A2): začne útěk, nebo se v něm postoupí o patro výš (uloží).
        /// False = schody vedou rovnou domů.
        /// </summary>
        public static bool Climb()
        {
            if (!AutoSave.Climb(State)) return false;
            if (StolenBy > 0 && !returning) { StolenItem = null; StolenBy = 0; }
            Speak("");
            GameEvents.RaiseClimbed();
            return true;
        }

        // ---------------- příběh ----------------

        /// <summary>Hráč našel deník. Zůstane mu i po smrti.</summary>
        public static void FindDiary(string id)
        {
            if (!State.Story.Find(id)) return;
            AutoSave.Save(State, SaveReason.StoryChanged);
            GameEvents.RaiseDiaryFound(id);
        }

        /// <summary>Co teď člověk ve vesnici řekne, a zapamatuje si, že to hráč slyšel.</summary>
        public static string TalkTo(TalkerId who)
        {
            string text = Config.story.Says(who, State.Story, out var key);
            if (text == null || State.Story.HasHeard(key)) return text;
            State.Story.Hear(key);
            AutoSave.Save(State, SaveReason.StoryChanged);
            return text;
        }

        /// <summary>Pán zla padl: závěr se ukáže, až hráč vyjde ven (nebo ho prsten vynese).</summary>
        public static void FinishStory()
        {
            State.Story.Finished = State.Story.EndingPending = true;
            AutoSave.Save(State, SaveReason.StoryChanged);
        }

        public static TradeResult Buy(IItem item)
        {
            int coins = State.Coins;
            var result = AutoSave.Buy(Shop, State, item);
            if (result == TradeResult.Ok) LogTrade("village_buy", item, coins);
            return result;
        }

        public static TradeResult Sell(SlotRef slot)
        {
            var item = State.Inventory.Get(slot);
            int coins = State.Coins;
            var result = AutoSave.Sell(Shop, State, slot);
            if (result == TradeResult.Ok) LogTrade("village_sell", item, coins);
            return result;
        }

        private static void LogTrade(string action, IItem item, int coinsBefore)
        {
            if (PlaytestLogger.Installed) PlaytestLogger.Detail(action, "item=" + ItemCode.Encode(item) + " coins_delta=" + (State.Coins - coinsBefore));
        }

        public static RuneResult InsertRune(SlotRef item, SlotRef rune)
        {
            var what = State.Inventory.Get(rune);
            var res = AutoSave.Runes(State, () => Runesmith.Insert(State, item, rune));
            if (res == RuneResult.Ok) GameEvents.RaiseRuneInserted(State.Inventory.Get(item).Id, what.Id);
            return res;
        }

        public static RuneResult RemoveRune(SlotRef item, int index, bool keep) => AutoSave.Runes(State, () => Runesmith.Remove(State, item, index, keep));
        public static RuneResult MergeRunes(Rune rune) => AutoSave.Runes(State, () => Runesmith.Merge(State, rune));

        public static TradeResult CollectFromWell()
        {
            var taken = new System.Collections.Generic.List<IItem>();
            var res = AutoSave.CollectFromWell(State, taken);
            foreach (var item in taken) GameEvents.RaiseWellCollected(item.Id);
            if (taken.Count > 0) Achievements.Grant(AchievementId.SpecialDelivery);
            return res;
        }

        // ---------------- vesnice ----------------

        private static void Arrive()
        {
            RestockRune();
            var what = Village.OnArrival(State, Rng, out int fine);
            switch (what)
            {
                case VillageEvent.Search: Say(fine > 0 ? Loc.F("The guards searched you and kept {0} coins.", fine) : Loc.T("The guards searched you and found nothing.")); break;
                case VillageEvent.WellRobbed: Say(Loc.T("Someone emptied the well before you came. A lock would help.")); break;
                case VillageEvent.Attack: Say(Loc.T("The villagers attacked you! You start the next run hurt.")); break;
                default: Say(Loc.T("You climb back up.")); break;
            }
        }

        private static void RestockRune()
        {
            var kinds = (RuneKind[])Enum.GetValues(typeof(RuneKind));
            State.RuneOffer = kinds[Rng.Next(kinds.Length)];
        }

        public static VillageResult DoRepair(Repair r)
        {
            var res = AutoSave.Village(State, () => Village.TryRepair(State, r));
            Stats.WeaponCare = 1f + Village.Effect(State, Repair.Workshop);
            return res;
        }
        /// <summary>Síla koupené přípravy, 0 = hráč ji nemá.</summary>
        public static float PrepPower(RunPrep prep) => State != null && State.Preps.Has(prep) ? Config.shop.Power(prep) : 0f;
        public static int PrepPrice(ShopConfig.PrepOffer offer) => Village.Price(State, DifficultyRules.Amount(offer.price, Difficulty.Prices));
        public static VillageResult BuyPrep(ShopConfig.PrepOffer offer) => AutoSave.Village(State, () => RunPreps.TryBuy(State, offer.prep, PrepPrice(offer)));
        public static int RunePrice => Village.Price(State, DifficultyRules.Amount(Config.runes.SellPrice, Difficulty.Prices));
        public static RuneResult BuyRune() => AutoSave.Runes(State, () => Runesmith.Buy(State, RunePrice));

        public static VillageResult BuyMaterial() => AutoSave.Village(State, () => Village.TryBuyMaterial(State));
        public static int CraftPrice(VillageConfig.Recipe recipe) => Village.Price(State, DifficultyRules.Amount(recipe.price, Difficulty.Prices));
        public static VillageResult Craft(VillageConfig.Recipe recipe) => AutoSave.Village(State,
            () => VillageCrafting.TryCraft(State, recipe.material, recipe.amount, recipe.product, recipe.upgradeFrom, CraftPrice(recipe)));

        public static ItemDefinition TrophyToDrop(string bossId)
        {
            foreach (var trophy in Config.village.trophies)
                if (trophy.boss != null && trophy.boss.Id == bossId && trophy.trophy != null && !State.DeliveredTrophies.Contains(trophy.trophy.Id))
                    return trophy.trophy;
            return null;
        }

        private static void DeliverTrophies()
        {
            foreach (var offer in Config.village.trophies)
            {
                if (offer.trophy == null || State.DeliveredTrophies.Contains(offer.trophy.Id)) continue;
                foreach (var slot in Inventory.AllSlots)
                {
                    if (State.Inventory.Get(slot)?.Id != offer.trophy.Id) continue;
                    State.Inventory.Remove(slot);
                    State.DeliveredTrophies.Add(offer.trophy.Id);
                    break;
                }
            }
        }

        public static bool CraftTrophy(VillageConfig.TrophyOffer offer)
        {
            if (State.IsOnRun || offer.trophy == null || !State.DeliveredTrophies.Contains(offer.trophy.Id) ||
                !State.CraftedTrophies.Add(offer.trophy.Id)) return false;
            AutoSave.Save(State, SaveReason.VillageChanged);
            return true;
        }

        public static bool HasTrophyReward(string id) => State != null && State.CraftedTrophies.Contains(id);

        public static string[] PathsAt(SpecialistId specialist)
        {
            if (State == null || !State.Log.Bosses.Exists(record => record.boss == "bone_knight")) return Array.Empty<string>();
            return (Character.Id, specialist) switch
            {
                ("knight", SpecialistId.Knight) => new[] { "Guardian", "Berserker" },
                ("thief", SpecialistId.Fence) => new[] { "Shadow", "Runner" },
                ("mage", SpecialistId.Mage) => new[] { "Firebinder", "Frostweaver" },
                ("archer", SpecialistId.Archer) => new[] { "Sniper", "Trapper" },
                _ => Array.Empty<string>(),
            };
        }

        public static bool ChooseClassPath(SpecialistId specialist, string path)
        {
            if (State.IsOnRun || !string.IsNullOrEmpty(State.ClassPath) || !PathsAt(specialist).Contains(path)) return false;
            State.ClassPath = path;
            AutoSave.Save(State, SaveReason.VillageChanged);
            return true;
        }

        public static bool HasPath(string path) => State != null && State.ClassPath == path;

        public static VillageConfig.QuestOffer? QuestFor(SpecialistId giver)
        {
            foreach (var offer in Config.village.quests)
                if (offer.giver == giver && offer.target != null && State.Story.DeepestFloor >= offer.minFloor)
                    return offer;
            return null;
        }

        private static bool QuestReady(string id)
        {
            foreach (var offer in Config.village.quests)
                if (offer.id == id) return State.Quest.progress >= offer.count;
            return false;
        }

        public static bool ActOnQuest(VillageConfig.QuestOffer offer, bool claim)
        {
            bool done = claim
                ? State.Quest.Claim(State, offer.id, offer.count, offer.reward, offer.coins)
                : State.Quest.Accept(State, offer.id);
            if (done) AutoSave.Save(State, SaveReason.VillageChanged);
            return done;
        }

        public static void QuestKill(EnemyDefinition enemy)
        {
            if (!State.IsOnRun || !State.Quest.Active || State.Quest.run != State.Log.Runs) return;
            foreach (var offer in Config.village.quests)
            {
                if (offer.id != State.Quest.id || offer.target != enemy || State.Quest.progress >= offer.count) continue;
                State.Quest.progress++;
                if (State.Quest.progress == offer.count) Say(Loc.T("The task is done. Come home alive to claim your reward."));
                return;
            }
        }
        public static VillageResult BuyPlainClothes() => AutoSave.Village(State, () => Village.TryBuyPlainClothes(State));
        public static VillageResult Disenchant(SlotRef slot)
        {
            var item = State.Inventory.Get(slot);
            int coins = State.Coins;
            var result = AutoSave.Village(State, () => Village.TryDisenchant(State, slot));
            if (result == VillageResult.Ok) LogTrade("village_disenchant", item, coins);
            return result;
        }
        public static VillageResult Bribe() => AutoSave.Village(State, () => Village.TryBribe(State));
        public static VillageResult Gift() => AutoSave.Village(State, () => Village.TryGift(State));

        private static float StealBonus => Character.StealBonus + Power(AbilityId.Pickpocket);
        public static float StealChance(IItem item) => Village.StealChance(State, item, StealBonus);
        public static VillageResult Steal(IItem item)
        {
            var res = AutoSave.Village(State, () => Village.TrySteal(State, item, StealBonus, Rng));
            if (res == VillageResult.Ok) Achievements.Grant(AchievementId.StickyFingers);
            if (PlaytestLogger.Installed) PlaytestLogger.Detail("village_theft", "item=" + ItemCode.Encode(item) + " result=" + res);
            return res;
        }
        /// <summary>Hráč si doma něco uložil nebo vzal.</summary>
        public static void StorageChanged() => AutoSave.Save(State, SaveReason.VillageChanged);

        public static WellSendResult SendToWell(SlotRef slot)
        {
            var item = State.Inventory.Get(slot);
            var res = AutoSave.SendToWell(State, slot, Village.WellCapacity(State), Village.WellSlots(State));
            if (res == WellSendResult.Ok && item != null) GameEvents.RaiseWellSent(item.Id, State.IsOnRun ? State.Run.Floor : 0);
            return res;
        }

        /// <summary>Skill právě postoupil: hláška a událost pro log a zvuk.</summary>
        private static void AnnounceLevel(SkillId skill)
        {
            int level = State.Skills[skill].Level;
            Say(HudText.LevelUp(skill, level));
            GameEvents.RaiseSkillLevelUp(skill.ToString().ToLowerInvariant(), level);
            if (State.Skills[skill].IsAtLimit)
                SayOnce("hint_skill_limit", Loc.T("This skill has reached its limit. A specialist in the village can raise it."));
        }

        public static void SayOnce(string key, string text)
        {
            if (State.Story.HasHeard(key)) return;
            State.Story.Hear(key);
            Say(text);
        }

        /// <summary>Hráč zabil nepřítele: XP do skillu, kterým útočil (XP × 1,2^(patro − 1)), při novém levelu hláška.</summary>
        public static void AwardKill(float enemyXp, int floor, SkillId by = SkillId.Melee)
        {
            if (State.Skills.OnEnemyKilled(enemyXp, floor, by) > 0) AnnounceLevel(by);
            if (by == SkillId.Magic) Mana.SetMax(MaxMana);
        }

        // ---------------- schopnosti a mana ----------------

        public static ManaPool Mana { get; private set; }
        private static float MaxMana => Character.BaseMana + State.Skills.ManaBonus;

        public static bool Knows(AbilityId id) => State != null && State.Abilities.Has(id);
        /// <summary>
        /// Postava schopnost umí od začátku a specialista jí k tomu zvedl strop: umí ji líp než ostatní (rytířův štít se nerozbije,
        /// zloděj se dřív přebije).
        /// </summary>
        public static bool Mastered(AbilityId id)
        {
            var a = State != null ? Config.skills.Ability(id) : null;
            if (a == null || !a.RaisesCap || State.Skills[a.Skill].Limit <= a.RequiredLevel) return false;
            foreach (var own in Character.StartingAbilities) if (own.Id == id) return true;
            return false;
        }
        /// <summary>Síla naučené schopnosti z assetu, 0 = hráč ji neumí.</summary>
        public static float Power(AbilityId id) => Knows(id) ? Config.skills.Ability(id).Power : 0f;

        public static void TickMana(float dt) => Mana.Tick(dt, Config.skills.ManaRegen * (Mana.Max / Character.BaseMana));

        /// <summary>Kolik many schopnost stojí: kdo se naučil šetřit, platí míň.</summary>
        public static float ManaCost(AbilityDefinition a) => a.ManaCost * (1f - Power(AbilityId.SecondSpell));
        /// <summary>Hráč má v ruce dýku.</summary>
        public static bool HoldsDagger => State.Inventory.HeldWeapon != null && Config.catalog.Find(State.Inventory.HeldWeapon.Id) is ItemDefinition d && d.IsDagger;

        public static void SpendMana(float cost)
        {
            Mana.TrySpend(cost);
            // ve vesnici by šlo kouzlit donekonečna bez hladu
            if (!State.IsOnRun || State.Skills.OnManaSpent(cost) <= 0) return;
            Mana.SetMax(MaxMana);
            AnnounceLevel(SkillId.Magic);
        }

        /// <summary>Specialista naučí schopnost (a u stropu zvedne skill). Uloží se.</summary>
        public static LearnResult Learn(AbilityDefinition ability)
        {
            var res = AutoSave.Learn(State, ability, PriceOf(ability));
            if (res == LearnResult.Ok) GameEvents.RaiseAbilityLearned(ability.Key);
            return res;
        }

        /// <summary>Hodí se tahle zbraň postavě? Truhly dávají každé třídě jen její zbraně; ostatní věci se hodí vždycky. Koupit jde kteroukoli.</summary>
        public static bool Suits(IItem item) => item.Type != ItemType.Weapon || item.WeaponKind == Character.Weapon;

        /// <summary>Co nabízí Martin.</summary>
        public static System.Collections.Generic.IEnumerable<ItemDefinition> Stock => Config.shop.Stock;

        /// <summary>Vaření: syrové maso v ruce se před jídlem upeče, když na to je mana.</summary>
        private static IItem Cook(IItem food)
        {
            if (food.Id != Config.rawMeat.Id || !Knows(AbilityId.Cooking) || !FoodRules.IsHungry(Hunger)) return food;
            float cost = ManaCost(Config.skills.Ability(AbilityId.Cooking));
            if (Mana.Value < cost) return food;
            SpendMana(cost);
            return Config.cookedMeat;
        }

        /// <summary>Hráč ušel kus kobky po svých: XP do Chůze. Ve vesnici ne, tam by šlo chodit donekonečna bez hladu.</summary>
        public static void AwardWalk(float tiles)
        {
            if (State.IsOnRun && State.Skills.OnWalked(tiles) > 0) AnnounceLevel(SkillId.Walking);
        }

        /// <summary>Hráč poprvé otevřel truhlu: XP do Lootění.</summary>
        public static void AwardChest()
        {
            if (State.Skills.OnChestOpened() > 0) AnnounceLevel(SkillId.Looting);
        }

        /// <summary>
        /// Hráč dostal zásah: XP do Obrany. Nový level zvedne Max HP (+1 za level) a o stejně se zvedne i aktuální HP,
        /// aby to v pruhu nevypadalo jako zranění. Smrtelný zásah se tím nezachrání.
        /// </summary>
        public static float AwardHit(string source = null, EnemyController by = null)
        {
            var defense = State.Skills.Defense;
            if (defense.IsMaxLevel || defense.IsAtLimit) return 0f;
            var attacker = by != null ? by.Definition : null;
            if (attacker == null && source != null)
                foreach (var floor in Config.floors)
                {
                    if (floor == null) continue;
                    foreach (var enemy in floor.EnemyPool)
                        if (enemy != null && enemy.Id == source) { attacker = enemy; break; }
                    if (attacker != null) break;
                }
            float weight = 1f;
            if (attacker != null && !attacker.IsBoss)
            {
                int depth = by != null ? by.Floor : State.Run?.Floor ?? 1;
                float threat = Mathf.Max(0, depth - 1) * 2f + Mathf.Sqrt(attacker.Xp);
                weight = SkillSet.DefenseTrainingWeight(defense.Level, threat, Config.skills.defenseTrainingGrace, Config.skills.defenseTrainingFade);
            }
            float xp = State.Skills.Rules.DefenseXpPerHit * weight;
            float maxBefore = Stats.MaxHp;
            if (State.Skills.OnPlayerHit(weight) <= 0) return xp;
            if (PlayerHp > 0) PlayerHp += Stats.MaxHp - maxBefore;
            AnnounceLevel(SkillId.Defense);
            return xp;
        }

        /// <summary>Zásah zbraní s runou Krve hráče vyléčí.</summary>
        public static void HealByHit() => Heal(Stats.Runes.HealPerHit);

        private static float curse;
        /// <summary>Kletba kultisty: dokud trvá, nic hráče nevyléčí.</summary>
        public static bool IsCursed => curse > 0;
        public static float CurseLeft => Mathf.Max(0f, curse);
        public static void Curse(float seconds) => curse = Mathf.Max(curse, seconds);
        public static void TickCurse(float dt) => curse -= dt;

        /// <summary>Jediná cesta, jak hráči vrátit životy: nejvýš do plných a pod kletbou nic. Vrací, kolik jich přibylo.</summary>
        public static float Heal(float hp)
        {
            if (IsCursed) return 0f;
            float before = PlayerHp;
            PlayerHp = Mathf.Max(before, Mathf.Min(Stats.MaxHp, before + hp));
            return PlayerHp - before;
        }

        /// <summary>Jak daleko svítí nejlepší lucerna, kterou má u sebe (dlaždice, 0 = žádnou nemá).</summary>
        public static float CarriedLight
        {
            get
            {
                float best = 0f;
                foreach (var it in State.Inventory.AllItems()) best = Mathf.Max(best, it.LightRadius);
                return best;
            }
        }

        /// <summary>
        /// Odchod z pauzy do hlavního menu: uloží se stejně jako při vypnutí hry, takže Continue pokračuje odsud.
        /// </summary>
        public static void LeaveToMenu()
        {
            if (!PracticePreview) AutoSave.Save(State, SaveReason.Quit);
            UiOpen = false;
        }

        /// <summary>Konec intra (dočteno nebo Skip).</summary>
        public static void FinishIntro()
        {
            MenuFlow.FinishIntro(State);
            State.Story.EndingPending = false;
            AutoSave.Save(State, SaveReason.IntroSeen);
        }

        /// <summary>Sní nebo vypije, co hráč drží v ruce (vybraný slot hotbaru). Vrací false, když to nejde.</summary>
        public static bool UseSelected()
        {
            var inv = State.Inventory;
            var item = inv.SelectedHotbarItem;
            if (item == null) return false;
            var slot = SlotRef.Hotbar(inv.SelectedHotbar - 1);
            if (item.Type == ItemType.Food)
            {
                // s plným hladem (vždy ve vesnici) se nejí, jídlo zůstane na výpravu
                item = Cook(item);
                var res = FoodRules.TryEat(Hunger, item, Rng);
                if (res == FoodResult.NotHungry) { Say(Loc.T("You are not hungry.")); return false; }
                inv.Remove(slot);
                if (res == FoodResult.Poisoned) { Poison.Apply(); Say(Loc.F("Ate {0}. You feel sick...", Name(item))); }
                else Say(Loc.F("Ate {0} (+{1} hunger)", Name(item), item.Nutrition));
                GameEvents.RaiseFoodEaten(item.Id, res == FoodResult.Poisoned ? "poisoned" : "ate");
                return true;
            }
            if (item.Type == ItemType.Consumable && item.HealAmount > 0)
            {
                if (PlayerHp >= Stats.MaxHp) { Say(Loc.T("You are already at full health.")); return false; }
                if (IsCursed) { Say(Loc.T("The curse keeps you from healing.")); return false; }
                inv.Remove(slot);
                float before = PlayerHp;
                Heal(item.HealAmount);
                Say(Loc.F("Healed {0}", item.HealAmount));
                GameEvents.RaisePotionUsed(item.Id, PlayerHp - before);
                return true;
            }
            return false;
        }

        /// <summary>Asset předmětu, i když jsou v něm runy.</summary>
        private static ItemDefinition Definition(IItem item) => RunedItem.Plain(item) as ItemDefinition;
        public static string Name(IItem item) => Definition(item) != null ? Definition(item).DisplayName : item.Id;
        public static Sprite Icon(IItem item) => Definition(item)?.Icon;
    }
}
