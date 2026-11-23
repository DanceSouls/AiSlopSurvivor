using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Base class for enemy movement / attack patterns.</summary>
    [RequireComponent(typeof(Enemy))]
    public abstract class EnemyBehaviour : MonoBehaviour
    {
        protected Enemy enemy;

        public virtual void OnInit(Enemy owner) => enemy = owner;

        /// <summary>Called every physics step while playing. toPlayer is flat (y = 0).</summary>
        public abstract Vector3 DesiredVelocity(Vector3 toPlayer, float dt);
    }
}
