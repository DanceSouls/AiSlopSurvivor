using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Slopocalypse
{
    /// <summary>
    /// Token gauge and the "Prompter" action (GDD 5): spend 25/50/100 Tokens for a random boost
    /// on a weapon, with a risk of backlash (stronger enemies) and Hallucination.
    /// </summary>
    public class TokenSystem : MonoBehaviour
    {
        public static readonly int[] TierCosts = { 25, 50, 100 };
        static readonly float[] BacklashChance = { 0.30f, 0.55f, 0.85f };
        static readonly float[] HallucinationChance = { 0.03f, 0.08f, 0.15f };
        static readonly float[] Power = { 0.5f, 1f, 1.6f };
        static readonly string[] PowerLabel = { "Faible", "Moyen", "Fort" };

        public float Tokens { get; private set; }
        public int TierIndex { get; private set; }
        public bool Forbidden { get; set; }
        public bool UsedThisRun { get; private set; }
        public int Capacity => Mathf.Max(0, Mathf.RoundToInt(player.Stats.Get(StatType.TokenCapacity)));
        public int SelectedCost => TierCosts[TierIndex];
        public string SelectedPowerLabel => PowerLabel[TierIndex];

        PlayerController player;
        InputAction promptAction, tier1, tier2, tier3, tierNext, tierPrev, scroll;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            promptAction = new InputAction("Prompt", InputActionType.Button, "<Keyboard>/space");
            promptAction.AddBinding("<Gamepad>/buttonSouth");
            tier1 = new InputAction("Tier1", InputActionType.Button, "<Keyboard>/1");
            tier1.AddBinding("<Keyboard>/numpad1");
            tier2 = new InputAction("Tier2", InputActionType.Button, "<Keyboard>/2");
            tier2.AddBinding("<Keyboard>/numpad2");
            tier3 = new InputAction("Tier3", InputActionType.Button, "<Keyboard>/3");
            tier3.AddBinding("<Keyboard>/numpad3");
            tierNext = new InputAction("TierNext", InputActionType.Button, "<Gamepad>/rightShoulder");
            tierPrev = new InputAction("TierPrev", InputActionType.Button, "<Gamepad>/leftShoulder");
            scroll = new InputAction("Scroll", InputActionType.Value, "<Mouse>/scroll/y");
        }

        IEnumerable<InputAction> Actions => new[] { promptAction, tier1, tier2, tier3, tierNext, tierPrev, scroll };

        void OnEnable()
        {
            foreach (InputAction a in Actions) a.Enable();
        }

        void OnDisable()
        {
            foreach (InputAction a in Actions) a.Disable();
        }

        void OnDestroy()
        {
            foreach (InputAction a in Actions) a.Dispose();
        }

        void Update()
        {
            if (!GameManager.IsPlaying || player.Health.IsDead || Forbidden) return;

            if (tier1.WasPressedThisFrame()) TierIndex = 0;
            if (tier2.WasPressedThisFrame()) TierIndex = 1;
            if (tier3.WasPressedThisFrame()) TierIndex = 2;
            if (tierNext.WasPressedThisFrame()) TierIndex = Mathf.Min(2, TierIndex + 1);
            if (tierPrev.WasPressedThisFrame()) TierIndex = Mathf.Max(0, TierIndex - 1);
            float s = scroll.ReadValue<float>();
            if (s > 0.1f) TierIndex = Mathf.Min(2, TierIndex + 1);
            else if (s < -0.1f) TierIndex = Mathf.Max(0, TierIndex - 1);

            if (promptAction.WasPressedThisFrame()) Prompt();
        }

        public void AddTokens(float amount)
        {
            if (Forbidden || amount <= 0f) return;
            Tokens = Mathf.Min(Capacity, Tokens + amount);
        }

        public void OnKill(Enemy e)
        {
            GameConfig cfg = GameManager.Instance.config;
            float mult = (e.IsElite ? 3f : 1f) * (e.IsBoss ? 20f : 1f);
            AddTokens(cfg.tokensPerKill * mult * player.Stats.Get(StatType.TokenGain) / 100f);
        }

        // ---------------- Prompt ----------------

        public void Prompt()
        {
            if (Forbidden)
            {
                ToastUI.Show("Le Luddite refuse les Tokens.", Color.gray);
                return;
            }
            int cost = SelectedCost;
            if (Tokens < cost)
            {
                ToastUI.Show("Pas assez de Tokens (" + cost + " requis)", Color.gray);
                return;
            }

            Tokens -= cost;
            UsedThisRun = true;
            GameManager gm = GameManager.Instance;
            gm.RegisterPrompt();

            float resistance = player.Stats.Get(StatType.SlopResistance) / 100f;
            bool gpu = player.Inventory.Has(ItemPassive.StolenGpu);
            float power = Power[TierIndex];

            foreach (Weapon w in player.Weapons.Weapons)
                if (w.Definition.passive == WeaponPassive.PromptModes) w.PromptMode = TierIndex + 1;

            if (Random.value < HallucinationChance[TierIndex] * (1f - resistance * 0.5f)) Hallucinate(power);
            else Boost(power);

            if (Random.value < BacklashChance[TierIndex] * (1f - resistance))
                Backlash(power * (1f - resistance) * (gpu ? 2f : 1f));
        }

        void Boost(float power)
        {
            IReadOnlyList<Weapon> weapons = player.Weapons.Weapons;
            var options = new List<int>();
            // 0 damage, 1 projectiles, 2 explosive, 3 cooldown, 4 pierce all, 5 turret
            options.Add(0);
            options.Add(3);
            options.Add(4);
            options.Add(5);
            bool hasProjectileWeapon = false;
            foreach (Weapon w in weapons)
                if (w.Definition.attack == AttackKind.Projectile) hasProjectileWeapon = true;
            if (hasProjectileWeapon)
            {
                options.Add(1);
                options.Add(2);
            }
            if (weapons.Count == 0) options = new List<int> { 5 };

            int choice = options[Random.Range(0, options.Count)];
            Weapon target = weapons.Count > 0 ? weapons[Random.Range(0, weapons.Count)] : null;
            if ((choice == 1 || choice == 2) && target != null && target.Definition.attack != AttackKind.Projectile)
            {
                foreach (Weapon w in weapons)
                    if (w.Definition.attack == AttackKind.Projectile) { target = w; break; }
            }

            string text;
            switch (choice)
            {
                case 0:
                    target.Boosts.AddTemporary(BoostType.Damage, 60f * power);
                    text = BoostText(BoostType.Damage, 60f * power, target);
                    break;
                case 1:
                    float proj = Mathf.Max(1f, Mathf.Round(2f * power));
                    target.Boosts.AddTemporary(BoostType.Projectiles, proj);
                    text = BoostText(BoostType.Projectiles, proj, target);
                    break;
                case 2:
                    float expl = Mathf.Min(100f, 100f * power);
                    target.Boosts.AddTemporary(BoostType.Explosive, expl);
                    text = BoostText(BoostType.Explosive, expl, target);
                    break;
                case 3:
                    float cd = Mathf.Min(70f, 50f * power);
                    target.Boosts.AddTemporary(BoostType.Cooldown, cd);
                    text = BoostText(BoostType.Cooldown, cd, target);
                    break;
                case 4:
                    float pierce = Mathf.Max(1f, Mathf.Round(2f * power));
                    foreach (Weapon w in weapons) w.Boosts.AddTemporary(BoostType.Pierce, pierce);
                    text = "+" + pierce + " transpercement sur toutes les armes";
                    break;
                default:
                    GameManager gm = GameManager.Instance;
                    if (gm.structures != null) gm.structures.AddTokenTurret(player, power);
                    text = "Une tourelle en plus";
                    break;
            }
            ToastUI.Show("Prompt (" + SelectedPowerLabel + ") : " + text, new Color(0.75f, 0.55f, 1f));
        }

        static string BoostText(BoostType t, float v, Weapon w) => WeaponBoosts.Describe(t, v) + " sur " + w.Definition.displayName;

        void Hallucinate(float power)
        {
            IReadOnlyList<Weapon> weapons = player.Weapons.Weapons;
            if (weapons.Count > 0 && Random.value < 0.5f)
            {
                Weapon w = weapons[Random.Range(0, weapons.Count)];
                w.Disable(5f);
                ToastUI.Show("Hallucination ! " + w.Definition.displayName + " désactivé 5 s", new Color(1f, 0.4f, 0.4f));
            }
            else
            {
                GameManager.Instance.Slop.AddTemporary(SlopEffect.EnemyDamage, 15f * power);
                ToastUI.Show("Hallucination ! Le boost profite aux ennemis", new Color(1f, 0.4f, 0.4f));
            }
        }

        void Backlash(float intensity)
        {
            GameManager gm = GameManager.Instance;
            SlopEffect effect = (SlopEffect)Random.Range(0, System.Enum.GetValues(typeof(SlopEffect)).Length);
            float value;
            switch (effect)
            {
                case SlopEffect.EnemyHp: value = 10f * intensity; break;
                case SlopEffect.EnemySpeed: value = 8f * intensity; break;
                case SlopEffect.EnemyDamage: value = 10f * intensity; break;
                case SlopEffect.RangedFireRate: value = 30f * intensity; break;
                case SlopEffect.ArmoredChance: value = 15f * intensity; break;
                case SlopEffect.ExtraElites:
                    value = Mathf.Max(1f, Mathf.Round(intensity));
                    gm.spawner.AddScheduledElites(Mathf.RoundToInt(value));
                    break;
                default: value = Mathf.Max(1f, Mathf.Round(2f * intensity)); break;
            }
            gm.Slop.AddTemporary(effect, value);
            ToastUI.Show("Contrecoup : " + SlopLevel.Format(effect, value), new Color(1f, 0.45f, 0.45f));
        }

        /// <summary>End of wave: boosts become residues (40 %, 60 % with the Carte Graphique Volée).</summary>
        public void OnWaveEnd()
        {
            float ratio = player.Inventory.Has(ItemPassive.StolenGpu) ? 0.6f : 0.4f;
            foreach (Weapon w in player.Weapons.Weapons) w.Boosts.EndWave(ratio);
            GameManager gm = GameManager.Instance;
            if (gm.structures != null) gm.structures.EndWaveResidues(ratio);
        }
    }
}
