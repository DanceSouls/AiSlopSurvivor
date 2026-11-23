using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Base for bosses (GDD 9.3): registers the boss bar and tracks phases.</summary>
    public abstract class BossBehaviour : EnemyBehaviour
    {
        public string[] phaseLines = { };
        protected int phase;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            phase = 0;
            GameManager.Instance.RegisterBoss(owner);
        }

        /// <summary>0, 1, 2 depending on remaining HP (thresholds 66 % / 33 %).</summary>
        protected int ComputePhase()
        {
            float ratio = enemy.MaxHp > 0 ? (float)enemy.Hp / enemy.MaxHp : 0f;
            int p = ratio > 0.66f ? 0 : ratio > 0.33f ? 1 : 2;
            if (p != phase)
            {
                phase = p;
                if (enemy.Flash != null) enemy.Flash.Flash(0.5f, Color.white);
                if (phaseLines != null && p - 1 < phaseLines.Length && p >= 1)
                    ToastUI.Show(phaseLines[p - 1], new Color(1f, 0.4f, 0.5f));
            }
            return phase;
        }

        protected void Ring(EnemyProjectile prefab, int count, float speed, float range, int damage, float offsetDeg)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, offsetDeg + 360f * i / count, 0f) * Vector3.forward;
                Shoot(prefab, dir, speed, range, damage, 0.3f);
            }
        }

        protected void HazardAt(DamageZone prefab, Vector3 pos, float radius, float duration, int damage, float warmup)
        {
            if (prefab == null) return;
            pos.y = 0.02f;
            PoolManager.Spawn(prefab, pos, Quaternion.identity).BeginHostile(radius, duration, 0.5f, damage, warmup);
        }
    }
}
