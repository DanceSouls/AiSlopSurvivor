using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Drone Livreur: flies across the arena and drops packages (supply crates or bombs).</summary>
    public class DeliveryDroneBehaviour : EnemyBehaviour
    {
        public float dropInterval = 2.2f;
        [Range(0f, 1f)] public float crateChance = 0.4f;
        public float bombRadius = 2f;
        public float bombDelay = 1.2f;

        Vector3 direction;
        float timer;
        bool entered;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            timer = dropInterval;
            entered = false;
            // Fly roughly over the player to the other side.
            PlayerController p = Player;
            Vector3 target = p != null ? p.Position : Vector3.zero;
            Vector2 r = Random.insideUnitCircle * 4f;
            direction = Flat(target + new Vector3(r.x, 0f, r.y) - transform.position).normalized;
            if (direction == Vector3.zero) direction = Vector3.right;
        }

        public override bool UsesPathfinding => false; // flies over everything

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                timer = dropInterval;
                Vector3 pos = transform.position;
                pos.y = 0.02f;
                if (Random.value < crateChance) Pickup.Spawn(PickupKind.Crate, pos, 1);
                else BombMarker.Spawn(pos, bombRadius, bombDelay, Mathf.Max(1, enemy.CurrentDamage * 3));
            }

            GameConfig cfg = GameManager.Instance.config;
            bool outside = cfg.IsOutsideArena(transform.position, 0f);
            if (!outside) entered = true;
            if (entered && cfg.IsOutsideArena(transform.position, 3f))
            {
                enemy.Die(false); // left the arena
                return Vector3.zero;
            }
            return direction * enemy.CurrentSpeed;
        }
    }
}
