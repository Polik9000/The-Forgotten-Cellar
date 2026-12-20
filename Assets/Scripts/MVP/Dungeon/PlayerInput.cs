using UnityEngine;

namespace TFC.Game
{
    /// <summary>Příkazy hráče za jeden snímek. Jednorázové akce platí jen v tom snímku, ve kterém je Poll vrátí.</summary>
    public struct PlayerCommands
    {
        public Vector2 move;
        public bool attack;
        public bool interact;
        public bool use;
        public bool toggleInventory;
        /// <summary>1–4 = výběr slotu hotbaru, 0 = beze změny.</summary>
        public int hotbar;
    }

    /// <summary>Zdroj vstupu pro PlayerController. Klávesnice v hře, skript u bota.</summary>
    public interface IPlayerInput
    {
        PlayerCommands Poll();
    }

    /// <summary>Klávesnice a myš (starý Input Manager, shodně se zbytkem projektu).</summary>
    public class KeyboardInput : IPlayerInput
    {
        public PlayerCommands Poll()
        {
            var c = new PlayerCommands();
            c.move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            c.attack = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
            c.interact = Input.GetKeyDown(KeyCode.E);
            c.use = Input.GetKeyDown(KeyCode.F);
            c.toggleInventory = Input.GetKeyDown(KeyCode.Tab);
            if (Input.GetKeyDown(KeyCode.Alpha1)) c.hotbar = 1;
            else if (Input.GetKeyDown(KeyCode.Alpha2)) c.hotbar = 2;
            else if (Input.GetKeyDown(KeyCode.Alpha3)) c.hotbar = 3;
            else if (Input.GetKeyDown(KeyCode.Alpha4)) c.hotbar = 4;
            return c;
        }
    }

    /// <summary>Vstup řízený kódem (bot, testy). Pohyb je trvalý, ostatní akce se spotřebují prvním Poll.</summary>
    public class ScriptedInput : IPlayerInput
    {
        public Vector2 Move;
        private PlayerCommands pending;

        public void Attack() { pending.attack = true; }
        public void Interact() { pending.interact = true; }
        public void Use() { pending.use = true; }
        public void ToggleInventory() { pending.toggleInventory = true; }
        public void SelectHotbar(int n) { pending.hotbar = n; }

        public PlayerCommands Poll()
        {
            var c = pending;
            c.move = Move;
            pending = default;
            return c;
        }
    }
}
