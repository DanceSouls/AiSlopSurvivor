using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Slopocalypse
{
    public enum GameState { Playing, Shop, Paused, GameOver }

    /// <summary>Run loop (GDD 3.1): wave → shop → next wave → … → death.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public static bool IsPlaying => Instance != null && Instance.State == GameState.Playing;

        [Header("Data")]
        public GameConfig config;
        public WaveTable waveTable;
        [Tooltip("Used when the Game scene is played directly, without the menu.")]
        public CharacterDefinition defaultCharacter;
        public PlayerController playerPrefab;

        [Header("Systems")]
        public Transform playerSpawn;
        public WaveSpawner spawner;
        public ShopSystem shop;
        public StructureManager structures;

        [Header("UI")]
        public ShopPanel shopPanel;
        public GameOverPanel gameOverPanel;
        public PausePanel pausePanel;
        public StatsOverlay statsOverlay;
        public string mainMenuScene = "MainMenu";

        public GameState State { get; private set; }
        public PlayerController Player { get; private set; }
        public CharacterDefinition Character { get; private set; }
        public SlopLevel Slop { get; } = new SlopLevel();
        public int Temperature { get; private set; }
        public int Wave { get; private set; }
        public int Kills { get; private set; }
        public float WaveTimeLeft { get; private set; }
        public float WaveDuration { get; private set; }
        public float SurvivalTime { get; private set; }
        public bool IsBossWave { get; private set; }
        public Enemy CurrentBoss { get; private set; }

        ArenaTheme arenaTheme;
        bool bossDefeated;
        int killsToFlush, scraperKillsToFlush, promptsToFlush;
        InputAction pauseAction;
        InputAction statsAction;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Layers.ApplyCollisionRules();
            EnemyRegistry.Clear();
            if (spawner == null) spawner = GetComponent<WaveSpawner>();
            if (shop == null) shop = GetComponent<ShopSystem>();
            if (structures == null) structures = GetComponent<StructureManager>();

            pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            pauseAction.AddBinding("<Gamepad>/start");
            statsAction = new InputAction("Stats", InputActionType.Button, "<Keyboard>/tab");
            statsAction.AddBinding("<Gamepad>/leftTrigger");
        }

        void OnEnable()
        {
            pauseAction?.Enable();
            statsAction?.Enable();
        }

        void OnDisable()
        {
            pauseAction?.Disable();
            statsAction?.Disable();
        }

        void OnDestroy()
        {
            pauseAction?.Dispose();
            statsAction?.Dispose();
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Start()
        {
            if (shopPanel) shopPanel.Hide();
            if (gameOverPanel) gameOverPanel.Hide();
            if (pausePanel) pausePanel.Hide();
            if (statsOverlay) statsOverlay.Hide();

            Temperature = GameSession.Temperature;
            Slop.residueRatio = 0.4f;
            arenaTheme = FindAnyObjectByType<ArenaTheme>();
            Character = GameSession.SelectedCharacter != null ? GameSession.SelectedCharacter : defaultCharacter;
            SpawnPlayer();
            StartWave(1);
        }

        void SpawnPlayer()
        {
            Vector3 pos = playerSpawn != null ? playerSpawn.position : new Vector3(0f, 0.8f, 0f);
            Player = Instantiate(playerPrefab, pos, Quaternion.identity);
            Player.name = "Player";

            if (Character != null)
            {
                Player.Stats.AddModifiers(Character.statModifiers);
                Player.Tokens.Forbidden = Character.tokensForbidden;
                if (Character.startingWeapon != null) Player.Weapons.Add(Character.startingWeapon, 0);
                foreach (ItemDefinition item in Character.startingItems)
                    if (item != null) Player.Inventory.AddItem(item, 0);
                PlayerModel model = Player.GetComponent<PlayerModel>();
                if (model != null) model.Apply(Character);
            }
            Player.Health.ResetToFull();
            Player.Health.Died += OnPlayerDied;
        }

        void Update()
        {
            if (pauseAction.WasPressedThisFrame()) TogglePause();

            if (statsOverlay != null)
            {
                bool show = State == GameState.Playing && statsAction.IsPressed();
                if (show && !statsOverlay.gameObject.activeSelf) statsOverlay.Show(Player.Stats);
                else if (!show && statsOverlay.gameObject.activeSelf) statsOverlay.Hide();
            }

            if (State != GameState.Playing) return;
            SurvivalTime += Time.deltaTime;

            if (IsBossWave)
            {
                if (bossDefeated) EndWave();
            }
            else
            {
                WaveTimeLeft -= Time.deltaTime;
                if (WaveTimeLeft <= 0f) EndWave();
            }
        }

        public void StartWave(int wave)
        {
            Wave = wave;
            WaveTable.WaveSettings settings = waveTable.GetWave(wave);
            IsBossWave = waveTable.IsBossWave(wave);
            bossDefeated = false;
            CurrentBoss = null;
            WaveDuration = WaveTimeLeft = settings.duration;

            if (arenaTheme != null) arenaTheme.ApplyZone((wave - 1) / 10);
            if (shopPanel) shopPanel.Hide();
            SetState(GameState.Playing);

            Player.Effects.OnWaveStart();
            if (structures) structures.OnWaveStart(Player);
            EnemyDefinition boss = IsBossWave ? waveTable.GetBoss(wave) : null;
            spawner.BeginWave(wave, settings, config, boss);

            if (boss != null) ToastUI.Show("BOSS : " + boss.displayName, new Color(1f, 0.35f, 0.45f));
            else ToastUI.Show("Wave " + wave, Color.white);
        }

        public void RegisterBoss(Enemy boss) => CurrentBoss = boss;

        /// <summary>End of countdown (GDD 3.1): remaining enemies vanish, coins are collected, shop opens.</summary>
        void EndWave()
        {
            WaveTimeLeft = 0f;
            spawner.StopWave();
            EnemyRegistry.DespawnAll();
            ClearWaveObjects();
            if (structures) structures.Clear();
            Pickup.CollectAll(Player);

            Player.Tokens.OnWaveEnd();
            Slop.EndWave();
            Player.Effects.OnWaveEnd(Wave);
            FlushProgress(Wave);

            SetState(GameState.Shop);
            if (shopPanel) shopPanel.Open(Wave);
            else ContinueToNextWave();
        }

        public static void ClearWaveObjects()
        {
            ProjectileBase.DespawnAll();
            LobProjectile.DespawnAll();
            DamageZone.ClearAll();
            BombMarker.ClearAll();
            SpawnMarker.CancelAll();
        }

        public void ContinueToNextWave()
        {
            if (State != GameState.Shop) return;
            StartWave(Wave + 1);
        }

        void OnPlayerDied()
        {
            if (State == GameState.GameOver) return;
            spawner.StopWave();
            SetState(GameState.GameOver);
            int completed = Wave - 1;
            FlushProgress(completed);
            bool newRecord = GameSession.SaveRecord(Character, completed);
            int rank = Progress.AddScore(new Progress.Score
            {
                wave = Wave, kills = Kills, time = SurvivalTime,
                character = Character != null ? Character.displayName : "?", temperature = Temperature,
            });
            if (gameOverPanel) gameOverPanel.Show(this, completed, newRecord, rank);
        }

        void FlushProgress(int wavesCompleted)
        {
            var lockedBefore = new List<CharacterDefinition>();
            ShopCatalog catalog = config != null ? config.catalog : null;
            if (catalog != null && catalog.characters != null)
                foreach (CharacterDefinition c in catalog.characters)
                    if (c != null && !Progress.IsUnlocked(c)) lockedBefore.Add(c);

            Progress.Flush(killsToFlush, scraperKillsToFlush, promptsToFlush, wavesCompleted, Player.Tokens.UsedThisRun);
            killsToFlush = scraperKillsToFlush = promptsToFlush = 0;

            foreach (CharacterDefinition c in lockedBefore)
                if (Progress.IsUnlocked(c))
                    ToastUI.Show("Character unlocked: " + c.displayName + "!", new Color(1f, 0.85f, 0.2f));
        }

        public void RegisterKill(Enemy enemy, Weapon weapon)
        {
            if (enemy.IsDecoy) return;
            Kills++;
            killsToFlush++;
            if (enemy.Definition != null && enemy.Definition.id == "scraper") scraperKillsToFlush++;

            if (Player != null)
            {
                Player.Tokens.OnKill(enemy);
                Player.Effects.OnKill(enemy);
            }
            if (weapon != null) weapon.OnKill(enemy);

            if (enemy.IsBoss && enemy == CurrentBoss)
            {
                bossDefeated = true;
                CurrentBoss = null;
            }
        }

        public void RegisterPrompt() => promptsToFlush++;

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                SetState(GameState.Paused);
                if (pausePanel) pausePanel.Show();
            }
            else if (State == GameState.Paused)
            {
                if (pausePanel) pausePanel.Hide();
                SetState(GameState.Playing);
            }
        }

        public void Retry() => LoadScene(SceneManager.GetActiveScene().name);
        public void BackToMenu() => LoadScene(mainMenuScene);

        void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        void SetState(GameState state)
        {
            State = state;
            Time.timeScale = state == GameState.Playing ? 1f : 0f;
        }

        /// <summary>Enemy stat multiplier from the difficulty level.</summary>
        public float TemperatureMultiplier => 1f + config.temperatureStatPerLevel * Temperature;
    }
}
