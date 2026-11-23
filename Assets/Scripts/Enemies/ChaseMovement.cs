using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// Walks straight at the player. Optional telegraphed lunge
    /// (Main à Six Doigts: "se jette sur le joueur").
    /// </summary>
    public class ChaseMovement : EnemyBehaviour
    {
        [Header("Lunge (optional)")]
        public bool canLunge;
        [Tooltip("Starts the lunge when the player is closer than this (m).")]
        public float lungeTriggerDistance = 4f;
        [Tooltip("Stops and flashes for this long before lunging (telegraph).")]
        public float windupTime = 0.4f;
        public float lungeDuration = 0.35f;
        public float lungeSpeedMultiplier = 3f;
        public float lungeCooldown = 2.5f;
        public Color windupColor = new Color(1f, 0.2f, 0.2f);

        enum State { Chase, Windup, Lunge }
        State state;
        float timer;
        float cooldown;
        Vector3 lungeDir;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            state = State.Chase;
            cooldown = Random.Range(0.5f, lungeCooldown);
        }

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            Vector3 dir = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector3.zero;
            if (!canLunge) return dir * enemy.Speed;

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
                    return Vector3.zero;

                case State.Lunge:
                    timer -= dt;
                    if (timer <= 0f)
                    {
                        state = State.Chase;
                        cooldown = lungeCooldown;
                    }
                    return lungeDir * enemy.Speed * lungeSpeedMultiplier;

                default:
                    cooldown -= dt;
                    if (cooldown <= 0f && toPlayer.sqrMagnitude < lungeTriggerDistance * lungeTriggerDistance)
                    {
                        state = State.Windup;
                        timer = windupTime;
                        if (enemy.Flash != null) enemy.Flash.Flash(windupTime, windupColor);
                    }
                    return dir * enemy.Speed;
            }
        }
    }
}
