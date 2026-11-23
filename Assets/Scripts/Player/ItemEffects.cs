using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Item passives (GDD 7.2) that react to game events.</summary>
    public class ItemEffects : MonoBehaviour
    {
        PlayerController player;
        int firewallCharges;
        bool firstAidUsed, altF4Used, ctrlZUsed;
        static readonly List<Enemy> scratch = new List<Enemy>();

        PlayerController P => player != null ? player : player = GetComponent<PlayerController>();
        int Count(ItemPassive p) => P.Inventory.Count(p);

        public void OnWaveStart()
        {
            firewallCharges = Count(ItemPassive.Firewall);
            firstAidUsed = false;
            altF4Used = false;
        }

        /// <summary>Ferme Artisanale: harvest coins and heal at the end of the wave.</summary>
        public void OnWaveEnd(int wave)
        {
            int farms = Count(ItemPassive.FarmHarvest);
            if (farms > 0)
            {
                int coins = Mathf.Min(3 * wave, 45) * farms;
                P.Wallet.AddRaw(coins);
                P.Health.Heal(Mathf.Max(1, Mathf.RoundToInt(P.Health.Max * 0.05f * farms)), false);
                ToastUI.Show("Récolte de la ferme : +" + coins + " sous", new Color(0.5f, 0.9f, 0.4f));
            }
        }

        /// <summary>Returns true if the hit is fully blocked. May reduce the damage.</summary>
        public bool TryBlockHit(HitSource source, ref int damage)
        {
            if (firewallCharges > 0)
            {
                firewallCharges--;
                DamagePopup.SpawnText(P.Position, "Pare-feu", new Color(0.5f, 0.8f, 1f), 0.8f);
                P.Health.SetInvulnerable(0.3f);
                return true;
            }
            if (source == HitSource.TextProjectile)
            {
                int shields = Count(ItemPassive.AntiPromptShield);
                if (shields > 0 && Random.value < 1f - Mathf.Pow(0.75f, shields))
                {
                    DamagePopup.SpawnText(P.Position, "Prompt annulé", new Color(0.5f, 0.8f, 1f), 0.8f);
                    return true;
                }
            }
            if ((source == HitSource.Projectile || source == HitSource.TextProjectile) && Count(ItemPassive.FaradayCage) > 0)
                damage = Mathf.Max(1, Mathf.RoundToInt(damage * 0.8f));
            return false;
        }

        public void AfterHit()
        {
            PlayerHealth h = P.Health;
            float ratio = h.Max > 0 ? (float)h.Current / h.Max : 1f;

            if (!firstAidUsed && ratio < 0.3f && Count(ItemPassive.FirstAidKit) > 0)
            {
                firstAidUsed = true;
                h.Heal(Mathf.Max(1, Mathf.RoundToInt(h.Max * 0.25f * Count(ItemPassive.FirstAidKit))));
                ToastUI.Show("Kit de premiers secours !", DamagePopup.HealColor);
            }

            if (!altF4Used && ratio < 0.35f && Count(ItemPassive.AltF4) > 0)
            {
                altF4Used = true;
                var list = new List<Enemy>(EnemyRegistry.Active);
                int n = 0;
                foreach (Enemy e in list)
                {
                    if (e == null || !e.IsAlive || e.IsElite || e.IsBoss) continue;
                    e.Kill();
                    n++;
                }
                ToastUI.Show("Alt+F4 ! " + n + " ennemis fermés", new Color(1f, 0.55f, 0.1f));
            }
        }

        /// <summary>Ctrl+Z: once per run, cancels death.</summary>
        public bool TryPreventDeath()
        {
            if (ctrlZUsed || Count(ItemPassive.CtrlZ) == 0) return false;
            ctrlZUsed = true;
            P.Health.SetHp(Mathf.Max(1, P.Health.Max / 2));
            P.Health.SetInvulnerable(2f);
            Combat.EraseEnemyProjectiles(P.Position, 200f);
            ToastUI.Show("Ctrl+Z : mort annulée !", new Color(1f, 0.55f, 0.1f));
            return true;
        }

        /// <summary>Clé USB Infectée: kills may contaminate nearby enemies (virus DoT).</summary>
        public void OnKill(Enemy e)
        {
            int usb = Count(ItemPassive.InfectedUsb);
            if (usb == 0 || Random.value > 1f - Mathf.Pow(0.85f, usb)) return;
            float elemental = Mathf.Max(0f, 1f + P.Stats.Get(StatType.ElementalDamage) / 100f);
            Combat.EnemiesInRadius(e.transform.position, 2.5f, scratch, e);
            foreach (Enemy other in scratch) other.ApplyBurn(4f * elemental, 3f, null);
            if (scratch.Count > 0) DamagePopup.SpawnText(e.transform.position, "Virus !", new Color(0.4f, 1f, 0.4f), 0.6f);
        }
    }
}
