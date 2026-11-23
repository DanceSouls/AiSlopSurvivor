namespace Slopocalypse
{
    /// <summary>Detailed stats shown while Tab / LT is held in combat (GDD 12.1).</summary>
    public class StatsOverlay : Panel
    {
        public StatsView statsView;

        protected override void Wire() { }

        public void Show(PlayerStats stats)
        {
            gameObject.SetActive(true);
            if (statsView != null) statsView.Refresh(stats);
        }
    }
}
