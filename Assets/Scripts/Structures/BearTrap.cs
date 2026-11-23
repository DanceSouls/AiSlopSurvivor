using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Piège à Ours: immobilizes the first enemy for 2 s, then re-arms.</summary>
    public class BearTrap : Structure
    {
        public float triggerRadius = 0.7f;
        public float stunDuration = 2f;
        public int baseDamage = 5;
        public float rearmTime = 4f;
        public Transform jaws;

        float rearmTimer;

        public override void OnSpawned()
        {
            rearmTimer = 0f;
            if (jaws != null) jaws.gameObject.SetActive(true);
        }

        void Update()
        {
            if (!GameManager.IsPlaying || owner == null) return;
            if (rearmTimer > 0f)
            {
                rearmTimer -= Time.deltaTime;
                if (rearmTimer <= 0f && jaws != null) jaws.gameObject.SetActive(true);
                return;
            }
            Enemy e = FindEnemyWithin(triggerRadius);
            if (e == null) return;
            e.ApplyStun(stunDuration * power);
            e.TakeDamage(new DamageInfo { amount = Mathf.Max(1, Mathf.RoundToInt((baseDamage + 2f * Engineering) * power)) });
            DamagePopup.SpawnText(transform.position, "Clac !", Color.white, 0.5f);
            rearmTimer = rearmTime;
            if (jaws != null) jaws.gameObject.SetActive(false);
        }
    }
}
