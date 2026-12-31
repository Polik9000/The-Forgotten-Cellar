using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Převod GameState ⇄ JSON. Poškozená nebo chybějící data nikdy nevyhodí výjimku, vrátí nový stav.</summary>
    public static class SaveSerializer
    {
        /// <summary>Předmět se ukládá jako id, s runami jako id a jejich kódy (<see cref="ItemCode"/>).</summary>
        private static string Id(IItem i) => ItemCode.Encode(i);
        private static IItem Item(string code, ItemCatalog catalog) => ItemCode.Decode(code, catalog.Find);

        public static SaveData ToData(GameState s)
        {
            var d = new SaveData
            {
                coins = s.Coins,
                backpack = new string[Inventory.BackpackSize],
                gear = new string[Inventory.GearSize],
                hotbar = new string[Inventory.HotbarSize],
                selectedHotbar = s.Inventory.SelectedHotbar,
                wellItems = s.WellItems.Select(Id).ToArray(),
                meleeLevel = s.Skills.Melee.Level,
                meleeXp = s.Skills.Melee.XpIntoLevel,
                defenseLevel = s.Skills.Defense.Level,
                defenseXp = s.Skills.Defense.XpIntoLevel,
                walkingLevel = s.Skills.Walking.Level,
                walkingXp = s.Skills.Walking.XpIntoLevel,
                lootingLevel = s.Skills.Looting.Level,
                lootingXp = s.Skills.Looting.XpIntoLevel,
                rangedLevel = s.Skills.Ranged.Level,
                rangedXp = s.Skills.Ranged.XpIntoLevel,
                magicLevel = s.Skills.Magic.Level,
                magicXp = s.Skills.Magic.XpIntoLevel,
                limitsRaised = Array.ConvertAll(SkillSet.All, id => s.Skills[id].LimitsRaised),
                abilities = s.Abilities.Known.Select(a => a.ToString()).ToArray(),
                abilitySlots = new[] { s.Abilities.Slot(0)?.ToString() ?? "", s.Abilities.Slot(1)?.ToString() ?? "" },
                difficulty = s.Difficulty.ToString(),
                tuning = s.Values != null ? TuningCode.Format(s.Tuning) : "",
                runs = s.Log.Runs,
                playSeconds = s.Log.PlaySeconds,
                bossKills = s.Log.Bosses.ToArray(),
                tracksBossMeetings = true,
                bossMeetings = s.Log.BossMeetings.ToArray(),
                deaths = s.Log.Deaths.ToArray(),
                repairs = Array.ConvertAll((Repair[])Enum.GetValues(typeof(Repair)), r => s.Village.Level(r)),
                material = s.Village.Material,
                quest = s.Quest,
                deliveredTrophies = s.DeliveredTrophies.ToArray(),
                craftedTrophies = s.CraftedTrophies.ToArray(),
                classPath = s.ClassPath,
                storage = s.Village.Storage.Select(Id).ToArray(),
                suspicion = s.Village.Suspicion,
                plainClothes = s.Village.PlainClothes,
                ambushed = s.Village.Ambushed,
                caughtThisVisit = s.Village.CaughtThisVisit,
                stolenThisVisit = s.Village.StolenThisVisit,
                soldThisVisit = s.Village.SoldThisVisit,
                giftThisVisit = s.Village.GiftThisVisit,
                preps = s.Preps.All.Select(p => p.ToString()).ToArray(),
                runeOffer = s.RuneOffer?.ToString() ?? "",
                diaries = s.Story.Diaries.ToArray(),
                heard = s.Story.Heard.ToArray(),
                deepestFloor = s.Story.DeepestFloor,
                finished = s.Story.Finished,
                endingPending = s.Story.EndingPending,
                introSeen = s.IntroSeen,
                practicePending = s.PracticePending,
                character = s.CharacterId ?? "",
                inRun = s.IsOnRun,
            };
            if (s.IsOnRun && s.Suspended != null)
            {
                d.suspended = true;
                d.runSeed = s.Run.Seed;
                d.runFloor = s.Run.Floor;
                d.runHp = s.Suspended.Hp;
                d.runHunger = s.Suspended.Hunger;
                d.runMana = s.Suspended.Mana;
                d.midFloor = s.Suspended.Progress != null;
                if (d.midFloor) d.floor = s.Suspended.Progress;
                d.escapeStep = s.Run.EscapeStep;
                d.wellSent = s.WellSentThisRun;
                d.gearFound = new List<string>(s.Run.GearFound).ToArray();
            }
            for (int i = 0; i < d.backpack.Length; i++) d.backpack[i] = Id(s.Inventory.Get(SlotRef.Backpack(i)));
            for (int i = 0; i < d.gear.Length; i++) d.gear[i] = Id(s.Inventory.Get(new SlotRef(SlotArea.Gear, i)));
            for (int i = 0; i < d.hotbar.Length; i++) d.hotbar[i] = Id(s.Inventory.Get(SlotRef.Hotbar(i)));
            return d;
        }

        public static string ToJson(GameState s) => JsonUtility.ToJson(ToData(s), true);

        public static GameState NewGame(SkillConfig skills) => new GameState(skills.CreateSkillSet());

        /// <summary>
        /// Načte stav z JSON. Při chybě (null, prázdný, poškozený JSON, špatná verze) vrátí nový stav.
        /// Rozehraná výprava pokračuje; když v saveu její stav není, vyhodnotí se jako smrt (<see cref="RunFlow.ApplyDeath"/>).
        /// Neznámé id předmětů se přeskočí.
        /// </summary>
        public static GameState FromJson(string json, ItemCatalog catalog, SkillConfig skills, out bool loadedFromSave) =>
            FromJson(json, catalog, skills, out loadedFromSave, out _);

        /// <summary>Jako výše; <paramref name="lost"/> jsou věci ztracené odchodem ze hry během výpravy (null, když hráč na výpravě nebyl).</summary>
        /// <param name="plan">Patra kobky. Bez nich se odložená výprava nedá obnovit a počítá se jako odchod.</param>
        public static GameState FromJson(string json, ItemCatalog catalog, SkillConfig skills, out bool loadedFromSave, out List<IItem> lost, DungeonPlan plan = null)
        {
            loadedFromSave = false;
            lost = null;
            try
            {
                if (string.IsNullOrWhiteSpace(json)) return NewGame(skills);
                var d = JsonUtility.FromJson<SaveData>(json);
                if (d == null || d.version != 1) return NewGame(skills);

                var s = NewGame(skills);
                s.Coins = Math.Max(0, d.coins);
                s.IntroSeen = d.introSeen;
                s.PracticePending = d.practicePending;
                foreach (var id in d.diaries ?? new string[0]) s.Story.Find(id);
                foreach (var line in d.heard ?? new string[0]) s.Story.Hear(line);
                s.Story.Reach(d.deepestFloor);
                s.Story.Finished = d.finished;
                s.Story.EndingPending = d.endingPending;
                s.CharacterId = string.IsNullOrEmpty(d.character) ? null : d.character;
                var inWell = d.wellItems != null && d.wellItems.Length > 0 ? d.wellItems : new[] { d.wellItem };
                s.WellItems.AddRange(inWell.Select(code => Item(code, catalog)).Where(i => i != null));
                Fill(s.Inventory, SlotArea.Backpack, d.backpack, catalog);
                Fill(s.Inventory, SlotArea.Gear, d.gear, catalog);
                Fill(s.Inventory, SlotArea.Hotbar, d.hotbar, catalog);
                // starší save měl čtvrtý gear slot na zbraň; teď se zbraň drží v hotbaru
                var oldWeapon = d.gear != null && d.gear.Length > Inventory.GearSize ? Item(d.gear[Inventory.GearSize], catalog) : null;
                if (oldWeapon != null) s.Inventory.TryTake(oldWeapon);
                s.Inventory.SelectHotbar(d.selectedHotbar);
                int Raised(SkillId id) => d.limitsRaised != null && (int)id < d.limitsRaised.Length ? d.limitsRaised[(int)id] : 0;
                s.Skills.Melee.Restore(d.meleeLevel, d.meleeXp, Raised(SkillId.Melee));
                s.Skills.Defense.Restore(d.defenseLevel, d.defenseXp, Raised(SkillId.Defense));
                s.Skills.Walking.Restore(d.walkingLevel, d.walkingXp, Raised(SkillId.Walking));
                s.Skills.Looting.Restore(d.lootingLevel, d.lootingXp, Raised(SkillId.Looting));
                s.Skills.Ranged.Restore(d.rangedLevel, d.rangedXp, Raised(SkillId.Ranged));
                s.Skills.Magic.Restore(d.magicLevel, d.magicXp, Raised(SkillId.Magic));
                s.Abilities.Restore((d.abilities ?? new string[0]).Select(skills.Ability).Where(a => a != null),
                    SlotAbility(d, 0, skills), SlotAbility(d, 1, skills));

                if (Enum.TryParse(d.difficulty, out Difficulty level)) s.Difficulty = level;
                if (TuningCode.TryParse(d.tuning, out var tuning)) s.SetTuning(tuning);
                s.Log.Runs = d.runs;
                s.Log.PlaySeconds = d.playSeconds;
                if (d.bossKills != null) s.Log.Bosses.AddRange(d.bossKills);
                if (d.deaths != null) s.Log.Deaths.AddRange(d.deaths);
                if (d.tracksBossMeetings)
                {
                    if (d.bossMeetings != null) s.Log.BossMeetings.AddRange(d.bossMeetings);
                }
                else s.Log.RestoreLegacyMotherMeetings("mother_of_spiders", 4);
                foreach (Repair r in Enum.GetValues(typeof(Repair))) if (d.repairs != null && (int)r < d.repairs.Length) s.Village.SetLevel(r, d.repairs[(int)r]);
                s.Village.Material = Math.Max(0, d.material);
                s.Quest.Restore(d.quest);
                if (d.deliveredTrophies != null) s.DeliveredTrophies.UnionWith(d.deliveredTrophies);
                if (d.craftedTrophies != null) s.CraftedTrophies.UnionWith(d.craftedTrophies);
                s.ClassPath = d.classPath;
                s.Village.Storage.AddRange((d.storage ?? new string[0]).Select(id => Item(id, catalog)).Where(i => i != null));
                s.Village.AddSuspicion(d.suspicion);
                s.Village.PlainClothes = d.plainClothes;
                s.Village.Ambushed = d.ambushed;
                s.Village.CaughtThisVisit = d.caughtThisVisit;
                s.Village.StolenThisVisit = d.stolenThisVisit;
                s.Village.SoldThisVisit = d.soldThisVisit;
                s.Village.GiftThisVisit = d.giftThisVisit;
                foreach (var name in d.preps ?? new string[0]) if (Enum.TryParse(name, out RunPrep prep)) s.Preps.Add(prep);
                if (Enum.TryParse(d.runeOffer, out RuneKind offer)) s.RuneOffer = offer;

                if (d.inRun && d.suspended && plan != null && d.runFloor >= 1 && d.runFloor <= plan.LastFloor && d.runHp > 0)
                {
                    s.Run = RunState.Resume(d.runSeed, plan, d.runFloor, d.gearFound, d.escapeStep);
                    s.WellSentThisRun = Math.Max(d.wellSent, d.wellUsed ? 1 : 0);
                    // stav rozehraného patra patří k danému kroku; když krok neplatí, patro začne znovu
                    var progress = d.midFloor && s.Run.EscapeStep == Math.Max(0, d.escapeStep) ? d.floor : null;
                    s.Suspended = new SuspendedRun(d.runFloor, d.runHp, d.runHunger, d.runMana, progress, s.Run.EscapeStep);
                }
                else if (d.inRun) lost = RunFlow.ApplyDeath(s); // save ze starší verze: stav výpravy v něm není
                loadedFromSave = true;
                return s;
            }
            catch (Exception)
            {
                loadedFromSave = false;
                lost = null;
                return NewGame(skills);
            }
        }

        private static IAbility SlotAbility(SaveData d, int slot, SkillConfig skills) =>
            d.abilitySlots != null && slot < d.abilitySlots.Length ? skills.Ability(d.abilitySlots[slot]) : null;

        private static void Fill(Inventory inv, SlotArea area, string[] ids, ItemCatalog catalog)
        {
            if (ids == null) return;
            int max = area == SlotArea.Backpack ? Inventory.BackpackSize : area == SlotArea.Gear ? Inventory.GearSize : Inventory.HotbarSize;
            for (int i = 0; i < ids.Length && i < max; i++)
            {
                var item = Item(ids[i], catalog);
                if (item != null) inv.TryPlace(new SlotRef(area, i), item);
            }
        }
    }

    /// <summary>
    /// Soubor s uloženou hrou a vedle něj záloha předchozího uložení (.bak), ze které se načte, když je hlavní soubor poškozený
    /// nebo chybí. Cesta se předává zvenku (Application.persistentDataPath v hře, dočasná v testech).
    /// </summary>
    public class SaveFile
    {
        public string Path { get; }
        public SaveFile(string path) { Path = path; }

        // build bez poškození má vlastní soubor, aby nepřepsal rozehranou normální hru
#if TFC_NO_DAMAGE
        private const string FileName = "save-no-damage.json";
#else
        private const string FileName = "save.json";
#endif
        public static SaveFile AtDefaultPath() => new SaveFile(System.IO.Path.Combine(Application.persistentDataPath, FileName));

        public string BackupPath => Path + ".bak";
        public bool Exists => File.Exists(Path) || File.Exists(BackupPath);

        public void Write(GameState state)
        {
            string tmp = Path + ".tmp";
            File.WriteAllText(tmp, SaveSerializer.ToJson(state));
            // výměna najednou, dosavadní save se stane zálohou: v žádném okamžiku nechybí obojí
            if (File.Exists(Path)) File.Replace(tmp, Path, BackupPath);
            else File.Move(tmp, Path);
        }

        public GameState Load(ItemCatalog catalog, SkillConfig skills, out bool loadedFromSave) =>
            Load(catalog, skills, out loadedFromSave, out _);

        /// <summary>
        /// <paramref name="lost"/>: věci ztracené odchodem ze hry během výpravy, null, když hráč na výpravě nebyl.
        /// Když soubor drží jiný program, vyhodí výjimku: volající nesmí začít novou hru, přepsala by dobrý save.
        /// </summary>
        public GameState Load(ItemCatalog catalog, SkillConfig skills, out bool loadedFromSave, out List<IItem> lost, DungeonPlan plan = null)
        {
            var state = SaveSerializer.FromJson(Read(Path), catalog, skills, out loadedFromSave, out lost, plan);
            return loadedFromSave ? state : SaveSerializer.FromJson(Read(BackupPath), catalog, skills, out loadedFromSave, out lost, plan);
        }

        private const int ReadAttempts = 5, RetryMs = 60;

        /// <summary>Obsah souboru, null, když neexistuje. Antivirus nebo synchronizace ho můžou na chvilku zamknout, proto víc pokusů.</summary>
        private static string Read(string path)
        {
            if (!File.Exists(path)) return null;
            for (int attempt = 1; ; attempt++)
            {
                try { return File.ReadAllText(path); }
                catch (IOException) when (attempt < ReadAttempts) { System.Threading.Thread.Sleep(RetryMs); }
            }
        }

        /// <summary>Kam se odloží save, který nejde přečíst.</summary>
        public string UnreadablePath => Path + ".unreadable";

        /// <summary>Zkopíruje nečitelný save stranou, aby ho nová hra nepřepsala a dal se třeba zachránit.</summary>
        public void KeepUnreadable()
        {
            try { if (File.Exists(Path)) File.Copy(Path, UnreadablePath, true); }
            catch (Exception e) { Debug.LogWarning("[Save] nečitelný save se nepodařilo zálohovat: " + e.Message); }
        }

        public void Delete()
        {
            if (File.Exists(Path)) File.Delete(Path);
            if (File.Exists(BackupPath)) File.Delete(BackupPath);
        }
    }
}
