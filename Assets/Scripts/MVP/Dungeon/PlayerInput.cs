using UnityEngine;

namespace TFC.Game
{
    /// <summary>Příkazy hráče za jeden snímek. Jednorázové akce platí jen v tom snímku, ve kterém je Poll vrátí.</summary>
    public struct PlayerCommands
    {
        public Vector2 move;
        /// <summary>Použít, co hráč drží v ruce: zbraní udeřit, jídlo sníst, lektvar vypít.</summary>
        public bool attack, attackPressed;
        /// <summary>Kam hráč míří (místo ve světě). Bez míření (hasAim = false) se střílí na nejbližšího nepřítele.</summary>
        public Vector2 aimPoint;
        public bool hasAim;
        /// <summary>Schopnost na pravém tlačítku a na druhé klávese: právě stisknuto a drží se.</summary>
        public bool ability, abilityHeld, spell, spellHeld;
        public bool interact;
        public bool toggleInventory;
        /// <summary>1–4 = výběr slotu hotbaru, 0 = beze změny.</summary>
        public int hotbar;
        /// <summary>Kolečko myši: +1 další slot hotbaru, −1 předchozí.</summary>
        public int hotbarStep;
    }

    /// <summary>Zdroj vstupu pro PlayerController. Klávesnice v hře, skript u bota.</summary>
    public interface IPlayerInput
    {
        PlayerCommands Poll();
    }

    /// <summary>Klávesnice a myš (starý Input Manager, shodně se zbytkem projektu).</summary>
    public class KeyboardInput : IPlayerInput
    {
        private Camera cam;

        public PlayerCommands Poll()
        {
            var c = new PlayerCommands();
            c.move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            c.attack = c.attackPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
            if (cam == null) cam = Camera.main;
            if (cam != null) { c.aimPoint = cam.ScreenToWorldPoint(Input.mousePosition); c.hasAim = true; }
            c.ability = Input.GetMouseButtonDown(1);
            c.abilityHeld = Input.GetMouseButton(1);
            c.spell = Input.GetKeyDown(KeyCode.Q);
            c.spellHeld = Input.GetKey(KeyCode.Q);
            c.interact = Input.GetKeyDown(KeyCode.F);
            c.toggleInventory = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Tab);
            if (Input.GetKeyDown(KeyCode.Alpha1)) c.hotbar = 1;
            else if (Input.GetKeyDown(KeyCode.Alpha2)) c.hotbar = 2;
            else if (Input.GetKeyDown(KeyCode.Alpha3)) c.hotbar = 3;
            else if (Input.GetKeyDown(KeyCode.Alpha4)) c.hotbar = 4;
            // dolů = další slot, nahoru = předchozí, stejně jako v Minecraftu
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0) c.hotbarStep = wheel < 0 ? 1 : -1;
            return c;
        }
    }

    /// <summary>Vstup řízený kódem (bot, testy). Pohyb je trvalý, ostatní akce se spotřebují prvním Poll.</summary>
    public class ScriptedInput : IPlayerInput
    {
        public Vector2 Move;
        /// <summary>Kam míří; null = na nejbližšího nepřítele.</summary>
        public Vector2? Aim;
        /// <summary>Drží pravé tlačítko (blok, sprint).</summary>
        public bool HoldAbility;
        private PlayerCommands pending;

        public void Attack() { pending.attack = pending.attackPressed = true; }
        public void Ability() { pending.ability = true; }
        public void Spell() { pending.spell = true; }
        public void Interact() { pending.interact = true; }
        public void ToggleInventory() { pending.toggleInventory = true; }
        public void SelectHotbar(int n) { pending.hotbar = n; }

        public PlayerCommands Poll()
        {
            var c = pending;
            c.move = Move;
            c.hasAim = Aim.HasValue;
            c.aimPoint = Aim ?? Vector2.zero;
            c.abilityHeld |= HoldAbility;
            pending = default;
            return c;
        }
    }
}
