using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Keeps its distance and shoots slow "text bubbles" (Chatbot Bavard).</summary>
    public class RangedAttacker : EnemyBehaviour
    {
        public EnemyProjectile projectilePrefab;
        public float preferredDistance = 7f;
        public float fireRange = 10f;
        public float fireCooldown = 2.5f;
        public float windupTime = 0.35f;
        public float projectileSpeed = 6f;
        public float projectileRange = 12f;
        public Color windupColor = Color.white;
        [Tooltip("Chance to say a line when shooting (GDD 2.2).")]
        [Range(0f, 1f)] public float talkChance = 0.25f;
        public string[] lines = { "Bien sûr !", "Excellente question !", "Voici ce que j'ai trouvé…", "Je comprends tout à fait.", "En tant qu'IA…" };

        float fireTimer, strafeSign = 1f, strafeTimer;
        bool windingUp;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            fireTimer = Random.Range(1f, fireCooldown + 1f);
            windingUp = false;
            strafeSign = Random.value < 0.5f ? -1f : 1f;
        }

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            float dist = toPlayer.magnitude;
            if (dist <= fireRange)
            {
                float rate = GameManager.Instance.Slop.FireRateMultiplier;
                fireTimer -= dt * rate;
                if (!windingUp && fireTimer <= windupTime)
                {
                    windingUp = true;
                    if (enemy.Flash != null) enemy.Flash.Flash(windupTime, windupColor);
                }
                if (fireTimer <= 0f)
                {
                    Fire(toPlayer);
                    fireTimer = fireCooldown;
                    windingUp = false;
                }
            }

            strafeTimer -= dt;
            if (strafeTimer <= 0f)
            {
                strafeTimer = Random.Range(1.5f, 3f);
                if (Random.value < 0.4f) strafeSign = -strafeSign;
            }
            return KeepDistance(toPlayer, preferredDistance, ref strafeSign, enemy.CurrentSpeed);
        }

        void Fire(Vector3 toPlayer)
        {
            if (enemy.Mutation == Mutation.BurstFire)
            {
                for (int i = -1; i <= 1; i++)
                    Shoot(projectilePrefab, Quaternion.Euler(0f, i * 15f, 0f) * toPlayer, projectileSpeed, projectileRange, enemy.CurrentDamage);
            }
            else Shoot(projectilePrefab, toPlayer, projectileSpeed, projectileRange, enemy.CurrentDamage);

            if (lines != null && lines.Length > 0 && Random.value < talkChance)
                DamagePopup.SpawnText(transform.position, lines[Random.Range(0, lines.Length)], new Color(0.75f, 1f, 1f), 1.4f);
        }
    }
}
