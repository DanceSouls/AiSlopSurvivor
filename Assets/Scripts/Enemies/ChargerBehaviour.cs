using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Modèle Surentraîné: very slow tank that charges in a straight line after a telegraph.</summary>
    public class ChargerBehaviour : EnemyBehaviour
    {
        public float chargeTriggerDistance = 10f;
        public float windupTime = 0.9f;
        public float chargeDuration = 0.9f;
        public float chargeSpeedMultiplier = 5f;
        public float chargeCooldown = 5f;
        public Color windupColor = new Color(1f, 0.25f, 0.2f);

        enum State { Walk, Windup, Charge }
        State state;
        float timer, cooldown;
        Vector3 chargeDir;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            state = State.Walk;
            cooldown = Random.Range(2f, chargeCooldown);
        }

        /// <summary>The charge itself stays a straight line.</summary>
        public override bool UsesPathfinding => state == State.Walk;

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            Vector3 dir = toPlayer.normalized;
            switch (state)
            {
                case State.Windup:
                    timer -= dt;
                    chargeDir = dir;
                    if (timer <= 0f)
                    {
                        state = State.Charge;
                        timer = chargeDuration;
                    }
                    return Vector3.zero;
                case State.Charge:
                    timer -= dt;
                    if (timer <= 0f)
                    {
                        state = State.Walk;
                        cooldown = chargeCooldown;
                    }
                    return chargeDir * enemy.CurrentSpeed * chargeSpeedMultiplier;
                default:
                    cooldown -= dt;
                    if (cooldown <= 0f && toPlayer.magnitude < chargeTriggerDistance)
                    {
                        state = State.Windup;
                        timer = windupTime;
                        if (enemy.Flash != null) enemy.Flash.Flash(windupTime, windupColor);
                    }
                    return dir * enemy.CurrentSpeed;
            }
        }
    }
}
