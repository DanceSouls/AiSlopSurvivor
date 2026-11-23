using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Pondeur de Spam: keeps its distance and keeps spawning small spams while alive.</summary>
    public class SummonerBehaviour : EnemyBehaviour
    {
        public float preferredDistance = 8f;
        public float summonInterval = 3f;
        public int summonCount = 2;

        float timer, strafeSign = 1f;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            timer = summonInterval * 0.5f;
            strafeSign = Random.value < 0.5f ? -1f : 1f;
        }

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            if (enemy.CanSummon)
            {
                timer -= dt;
                if (timer <= 0.4f && timer + dt > 0.4f && enemy.Flash != null) enemy.Flash.Flash(0.4f, Color.white);
                if (timer <= 0f)
                {
                    timer = summonInterval;
                    GameManager.Instance.spawner.SpawnSummon(transform.position, summonCount);
                }
            }
            return KeepDistance(toPlayer, preferredDistance, ref strafeSign, enemy.CurrentSpeed);
        }
    }
}
