using System;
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
        public static HungerMeter Hunger { get; private set; }
        public static PlayerStats Stats { get; private set; }
        public static PoisonStatus Poison { get; private set; }
        public static SlowStatus Slow { get; private set; }
        public static System.Random Rng { get; private set; }
        public static float PlayerHp { get; set; }
        /// <summary>Otevřené okno (obchod, inventář): hráč se nehýbe.</summary>
        public static bool UiOpen { get; set; }
        /// <summary>Seed další výpravy (0 = náhodný). Test/bot ho nastaví kvůli opakovatelnosti.</summary>
        public static int NextRunSeed { get; set; }

        public static event Action<string> Message;
        public static string LastMessage { get; private set; } = "";
        public static float LastMessageTime { get; private set; } = -100f;

        public static void Say(string text)
        {
            LastMessage = text;
            LastMessageTime = Time.unscaledTime;
            Message?.Invoke(text);
        }

        public static void Init(GameConfig config, bool forceNew = false)
        {
            if (!forceNew && State != null && Config == config) return;
            Config = config;
            State = new GameState(config.skills.CreateSkillSet());
            State.Coins = config.startingCoins;
            State.Inventory.TryAdd(config.startingWeapon);
            State.Inventory.Equip(0);
            Shop = config.shop.CreateShop();
            Hunger = config.hunger.Create();
            Poison = config.status.CreatePoison();
            Slow = config.status.CreateWebSlow();
            Stats = new PlayerStats(config.player.MaxHp, State.Inventory, State.Skills);
            Rng = new System.Random(NextRunSeed != 0 ? NextRunSeed : Environment.TickCount);
            PlayerHp = Stats.MaxHp;
            UiOpen = false;
        }

        public static void StartRun()
        {
            int seed = NextRunSeed != 0 ? NextRunSeed : Rng.Next(1, int.MaxValue);
            RunFlow.StartRun(State, seed);
            Hunger.Refill();
            Poison = Config.status.CreatePoison();
            Slow = Config.status.CreateWebSlow();
        }

        public static void ReturnToVillage()
        {
            RunFlow.ReturnToVillage(State, Hunger);
            PlayerHp = Stats.MaxHp;
        }

        public static System.Collections.Generic.List<IItem> Die()
        {
            var lost = RunFlow.ApplyDeath(State, Hunger);
            PlayerHp = Stats.MaxHp;
            return lost;
        }

        /// <summary>Spotřebuje předmět ve vybraném slotu hotbaru (jídlo, lektvar). Vrací false, když nejde.</summary>
        public static bool UseSelected()
        {
            var inv = State.Inventory;
            var item = inv.SelectedHotbarItem;
            if (item == null) return false;
            var slot = SlotRef.Hotbar(inv.SelectedHotbar - 1);
            if (item.Type == ItemType.Food)
            {
                inv.Remove(slot);
                bool poisoned = FoodRules.Eat(Hunger, item, Rng);
                if (poisoned) { Poison.Apply(); Say("You feel sick..."); }
                else Say("Ate " + Name(item));
                return true;
            }
            if (item.Type == ItemType.Consumable && item.HealAmount > 0)
            {
                inv.Remove(slot);
                PlayerHp = Mathf.Min(Stats.MaxHp, PlayerHp + item.HealAmount);
                Say("Healed " + item.HealAmount);
                return true;
            }
            return false;
        }

        public static string Name(IItem item) => (item as ItemDefinition) != null ? ((ItemDefinition)item).DisplayName : item.Id;
        public static Sprite Icon(IItem item) => (item as ItemDefinition)?.Icon;
    }
}
