using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Allies that follow the player during a wave (Drone Rebelle, Chat de Gouttière).</summary>
    public abstract class Companion : MonoBehaviour, IPoolable
    {
        protected PlayerController owner;
        protected float Engineering => owner != null ? owner.Stats.Get(StatType.Engineering) : 0f;

        public virtual void Setup(PlayerController player) => owner = player;
        public virtual void OnSpawned() { }
        public virtual void OnDespawned() { }
    }
}
