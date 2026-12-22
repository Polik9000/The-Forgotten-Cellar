using System;
using System.Collections.Generic;
using System.IO;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Převod GameState ⇄ JSON. Poškozená nebo chybějící data nikdy nevyhodí výjimku, vrátí nový stav.</summary>
    public static class SaveSerializer
    {
        private static string Id(IItem i) => i == null ? "" : i.Id;

        public static SaveData ToData(GameState s)
        {
            var d = new SaveData
            {
                coins = s.Coins,
                backpack = new string[Inventory.BackpackSize],
                gear = new string[Inventory.GearSize],
                hotbar = new string[Inventory.HotbarSize],
                selectedHotbar = s.Inventory.SelectedHotbar,
                wellItem = Id(s.WellItem),
                meleeLevel = s.Skills.Melee.Level,
                meleeXp = s.Skills.Melee.XpIntoLevel,
                defenseLevel = s.Skills.Defense.Level,
                defenseXp = s.Skills.Defense.XpIntoLevel,
                introSeen = s.IntroSeen,
                inRun = s.IsOnRun,
            };
            for (int i = 0; i < d.backpack.Length; i++) d.backpack[i] = Id(s.Inventory.Get(SlotRef.Backpack(i)));
            for (int i = 0; i < d.gear.Length; i++) d.gear[i] = Id(s.Inventory.Get(new SlotRef(SlotArea.Gear, i)));
            for (int i = 0; i < d.hotbar.Length; i++) d.hotbar[i] = Id(s.Inventory.Get(SlotRef.Hotbar(i)));
            return d;
        }

        public static string ToJson(GameState s) => JsonUtility.ToJson(ToData(s), true);

        public static GameState NewGame(SkillConfig skills) => new GameState(skills.CreateSkillSet());

        /// <summary>
        /// Načte stav z JSON. Při chybě (null, prázdný, poškozený JSON, špatná verze) vrátí nový stav.
        /// Pokud byla hra uložená během výpravy, vyhodnotí se jako smrt (<see cref="RunFlow.ApplyDeath"/>).
        /// Neznámé id předmětů se přeskočí.
        /// </summary>
        public static GameState FromJson(string json, ItemCatalog catalog, SkillConfig skills, out bool loadedFromSave) =>
            FromJson(json, catalog, skills, out loadedFromSave, out _);

        /// <summary>Jako výše; <paramref name="lost"/> jsou věci ztracené odchodem ze hry během výpravy (null, když hráč na výpravě nebyl).</summary>
        public static GameState FromJson(string json, ItemCatalog catalog, SkillConfig skills, out bool loadedFromSave, out List<IItem> lost)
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
                s.WellItem = catalog.Find(d.wellItem);
                Fill(s.Inventory, SlotArea.Backpack, d.backpack, catalog);
                Fill(s.Inventory, SlotArea.Gear, d.gear, catalog);
                Fill(s.Inventory, SlotArea.Hotbar, d.hotbar, catalog);
                s.Inventory.SelectHotbar(d.selectedHotbar);
                s.Skills.Melee.Restore(d.meleeLevel, d.meleeXp);
                s.Skills.Defense.Restore(d.defenseLevel, d.defenseXp);

                if (d.inRun) lost = RunFlow.ApplyDeath(s); // odchod ze hry během výpravy = smrt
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

        private static void Fill(Inventory inv, SlotArea area, string[] ids, ItemCatalog catalog)
        {
            if (ids == null) return;
            int max = area == SlotArea.Backpack ? Inventory.BackpackSize : area == SlotArea.Gear ? Inventory.GearSize : Inventory.HotbarSize;
            for (int i = 0; i < ids.Length && i < max; i++)
            {
                var item = catalog.Find(ids[i]);
                if (item != null) inv.TryPlace(new SlotRef(area, i), item);
            }
        }
    }

    /// <summary>Soubor s uloženou hrou. Cesta se předává zvenku (Application.persistentDataPath v hře, dočasná v testech).</summary>
    public class SaveFile
    {
        public string Path { get; }
        public SaveFile(string path) { Path = path; }

        public static SaveFile AtDefaultPath() => new SaveFile(System.IO.Path.Combine(Application.persistentDataPath, "save.json"));

        public bool Exists => File.Exists(Path);

        public void Write(GameState state)
        {
            string tmp = Path + ".tmp";
            File.WriteAllText(tmp, SaveSerializer.ToJson(state));
            // výměna najednou: starý save nikdy nezmizí dřív, než je na jeho místě nový
            if (File.Exists(Path)) File.Replace(tmp, Path, null);
            else File.Move(tmp, Path);
        }

        public GameState Load(ItemCatalog catalog, SkillConfig skills, out bool loadedFromSave) =>
            Load(catalog, skills, out loadedFromSave, out _);

        /// <summary><paramref name="lost"/>: věci ztracené odchodem ze hry během výpravy, null, když hráč na výpravě nebyl.</summary>
        public GameState Load(ItemCatalog catalog, SkillConfig skills, out bool loadedFromSave, out List<IItem> lost)
        {
            string json = null;
            try { if (Exists) json = File.ReadAllText(Path); } catch (Exception) { json = null; }
            return SaveSerializer.FromJson(json, catalog, skills, out loadedFromSave, out lost);
        }

        /// <summary>Kam se odloží save, který nejde přečíst.</summary>
        public string UnreadablePath => Path + ".unreadable";

        /// <summary>Zkopíruje nečitelný save stranou, aby ho nová hra nepřepsala a dal se třeba zachránit.</summary>
        public void KeepUnreadable()
        {
            try { if (Exists) File.Copy(Path, UnreadablePath, true); }
            catch (Exception e) { Debug.LogWarning("[Save] nečitelný save se nepodařilo zálohovat: " + e.Message); }
        }

        public void Delete()
        {
            if (File.Exists(Path)) File.Delete(Path);
        }
    }
}
