using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Physics layers created by the builder (Slopocalypse menu).</summary>
    public static class Layers
    {
        public const string PlayerName = "Player";
        public const string EnemyName = "Enemy";

        public static int Player => LayerMask.NameToLayer(PlayerName);
        public static int Enemy => LayerMask.NameToLayer(EnemyName);

        /// <summary>Falls back to "everything" if the layer is missing (hits are filtered by component anyway).</summary>
        public static int PlayerMask => Player < 0 ? ~0 : 1 << Player;
        public static int EnemyMask => Enemy < 0 ? ~0 : 1 << Enemy;

        /// <summary>Enemies overlap the player (contact damage is distance based) but push each other.</summary>
        public static void ApplyCollisionRules()
        {
            if (Player >= 0 && Enemy >= 0)
                Physics.IgnoreLayerCollision(Player, Enemy, true);
        }
    }
}
