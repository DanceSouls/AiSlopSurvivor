using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Générateur d'Images: stays back and creates slop puddles under the player.</summary>
    public class ImageGeneratorBehaviour : EnemyBehaviour
    {
        public DamageZone puddlePrefab;
        public float preferredDistance = 9f;
        public float interval = 4f;
        public float puddleRadius = 1.6f;
        public float puddleDuration = 6f;
        public float warmup = 0.9f;

        float timer, strafeSign = 1f;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            timer = Random.Range(1.5f, interval);
        }

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                timer = interval;
                PlayerController p = Player;
                if (p != null && puddlePrefab != null && toPlayer.magnitude < 16f)
                {
                    Vector2 r = Random.insideUnitCircle * 1.2f;
                    Vector3 pos = p.Position + new Vector3(r.x, 0f, r.y);
                    pos.y = 0.02f;
                    int dmg = Mathf.Max(1, enemy.CurrentDamage);
                    PoolManager.Spawn(puddlePrefab, pos, Quaternion.identity)
                        .BeginHostile(puddleRadius, puddleDuration, 0.5f, dmg, warmup);
                }
            }
            return KeepDistance(toPlayer, preferredDistance, ref strafeSign, enemy.CurrentSpeed);
        }
    }
}
