using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Base for structures placed at the start of each wave (GDD 7.1), scaled by Ingénierie.</summary>
    public abstract class Structure : MonoBehaviour, IPoolable
    {
        protected PlayerController owner;
        protected float power = 1f;

        public virtual void Setup(PlayerController player, float powerMultiplier)
        {
            owner = player;
            power = powerMultiplier;
        }

        protected float Engineering => owner != null ? owner.Stats.Get(StatType.Engineering) : 0f;
        /// <summary>Générateur de Secours: +20 % fire rate each.</summary>
        protected float RateMultiplier => owner != null ? 1f + 0.2f * owner.Inventory.Count(ItemPassive.BackupGenerator) : 1f;

        protected Enemy FindEnemyWithin(float distance) => EnemyRegistry.FindNearest(transform.position, distance);

        public virtual void OnSpawned() { }
        public virtual void OnDespawned() { }
    }
}
