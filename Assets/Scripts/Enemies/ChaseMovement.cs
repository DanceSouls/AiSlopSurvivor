using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// Walks straight at the player (Blob, Spam, Bot de Review). Optional telegraphed lunge
    /// (Main à Six Doigts: "se jette sur le joueur").
    /// </summary>
    public class ChaseMovement : EnemyBehaviour
    {
        [Header("Lunge (optional)")]
        public bool canLunge;
        public float lungeTriggerDistance = 4f;
        public float windupTime = 0.4f;
        public float lungeDuration = 0.35f;
        public float lungeSpeedMultiplier = 3f;
        public float lungeCooldown = 2.5f;
        public Color windupColor = new Color(1f, 0.2f, 0.2f);

        [Header("Wobble")]
        [Tooltip("Sideways wandering so swarms don't form a single line.")]
        public float wobble = 0.25f;

        [Header("Facing")]
        [Tooltip("How fast the enemy turns toward its movement direction (deg/sec).")]
        public float turnSpeed = 720f;
        [Tooltip("Set to true if the mesh's front faces -Z instead of +Z.")]
        public bool invertForward;

        enum State { Chase, Windup, Lunge }
        State state;
        float timer, cooldown, phase;
        Vector3 lungeDir;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            state = State.Chase;
            cooldown = Random.Range(0.5f, lungeCooldown);
            phase = Random.value * 10f;
        }

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            Vector3 dir = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector3.zero;
            phase += dt;
            Vector3 side = new Vector3(-dir.z, 0f, dir.x) * Mathf.Sin(phase * 2f) * wobble;

            Vector3 velocity;
            // Face where it walks: around an obstacle, that is the path, not the player.
            Vector3 faceDir = enemy.NavDirection != Vector3.zero ? enemy.NavDirection : dir;

            if (!canLunge)
            {
                velocity = (dir + side).normalized * enemy.CurrentSpeed;
            }
            else
            {
                switch (state)
                {
                    case State.Windup:
                        timer -= dt;
                        if (timer <= 0f)
                        {
                            state = State.Lunge;
                            timer = lungeDuration;
                            lungeDir = dir;
                        }
                        velocity = Vector3.zero;
                        break;

                    case State.Lunge:
                        timer -= dt;
                        if (timer <= 0f)
                        {
                            state = State.Chase;
                            cooldown = lungeCooldown;
                        }
                        velocity = lungeDir * enemy.CurrentSpeed * lungeSpeedMultiplier;
                        faceDir = lungeDir.sqrMagnitude > 0.0001f ? lungeDir.normalized : dir;
                        break;

                    default:
                        cooldown -= dt;
                        if (cooldown <= 0f && toPlayer.sqrMagnitude < lungeTriggerDistance * lungeTriggerDistance)
                        {
                            state = State.Windup;
                            timer = windupTime;
                            if (enemy.Flash != null) enemy.Flash.Flash(windupTime, windupColor);
                        }
                        velocity = (dir + side).normalized * enemy.CurrentSpeed;
                        break;
                }
            }

            RotateToward(faceDir, dt);
            return velocity;
        }

        void RotateToward(Vector3 dir, float dt)
        {
            if (dir.sqrMagnitude <= 0.0001f) return;
            Vector3 flatDir = new Vector3(dir.x, 0f, dir.z).normalized;
            if (invertForward) flatDir = -flatDir;

            Quaternion targetRot = Quaternion.LookRotation(flatDir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * dt);
        }
    }
}