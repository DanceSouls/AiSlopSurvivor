using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Hallucination: comes in groups of copies; only one is real. Blinks around.</summary>
    public class HallucinationBehaviour : EnemyBehaviour
    {
        public float blinkMin = 2.5f;
        public float blinkMax = 4f;
        public float blinkDistance = 3f;

        float timer;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            timer = Random.Range(blinkMin, blinkMax);
        }

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                timer = Random.Range(blinkMin, blinkMax);
                Vector2 r = Random.insideUnitCircle.normalized * blinkDistance;
                Vector3 p = GameManager.Instance.config.ClampToArena(transform.position + new Vector3(r.x, 0f, r.y), 1f);
                p.y = enemy.height;
                enemy.Body.position = p;
                transform.position = p;
                if (enemy.Flash != null) enemy.Flash.Flash(0.15f, new Color(0.8f, 0.9f, 1f));
            }
            return toPlayer.normalized * enemy.CurrentSpeed;
        }
    }
}
