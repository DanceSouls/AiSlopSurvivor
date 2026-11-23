using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Slopocalypse
{
    public enum GameState { Playing, WaveEnd, Paused, GameOver }

    /// <summary>Run loop (GDD 3.1): wave → (shop, later) → next wave → death.</summary>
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

        [Header("Scene")]
        public Transform playerSpawn;
        public WaveSpawner spawner;

        [Header("UI")]
        public WaveEndPanel waveEndPanel;
        public GameOverPanel gameOverPanel;
        public PausePanel pausePanel;
        public string mainMenuScene = "MainMenu";

        public GameState State { get; private set; }
        public PlayerController Player { get; private set; }
        public CharacterDefinition Character { get; private set; }
        public int Wave { get; private set; }
        public int Kills { get; private set; }
        public float WaveTimeLeft { get; private set; }
        public float WaveDuration { get; private set; }
        public float SurvivalTime { get; private set; }

        InputAction pauseAction;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Layers.ApplyCollisionRules();
            EnemyRegistry.Clear();
            if (spawner == null) spawner = GetComponent<WaveSpawner>();

            pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            pauseAction.AddBinding("<Gamepad>/start");
        }

        void OnEnable() => pauseAction?.Enable();
        void OnDisable() => pauseAction?.Disable();

        void OnDestroy()
        {
            pauseAction?.Dispose();
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Start()
        {
            if (waveEndPanel) waveEndPanel.Hide();
            if (gameOverPanel) gameOverPanel.Hide();
            if (pausePanel) pausePanel.Hide();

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
                if (Character.startingWeapon != null) Player.Weapons.Add(Character.startingWeapon);
            }
            Player.Health.ResetToFull();
            Player.Health.Died += OnPlayerDied;
        }

        void Update()
        {
            if (pauseAction.WasPressedThisFrame()) TogglePause();
            if (State != GameState.Playing) return;

            SurvivalTime += Time.deltaTime;
            WaveTimeLeft -= Time.deltaTime;
            if (WaveTimeLeft <= 0f) EndWave();
        }

        public void StartWave(int wave)
        {
            Wave = wave;
            WaveTable.WaveSettings settings = waveTable.GetWave(wave);
            WaveDuration = WaveTimeLeft = settings.duration;
            if (waveEndPanel) waveEndPanel.Hide();
            SetState(GameState.Playing);
            spawner.BeginWave(wave, settings, config);
        }

        /// <summary>End of countdown (GDD 3.1): remaining enemies vanish, coins are collected.</summary>
        void EndWave()
        {
            WaveTimeLeft = 0f;
            spawner.StopWave();
            EnemyRegistry.DespawnAll();
            ProjectileBase.DespawnAll();
            Coin.CollectAll(Player.Wallet);
            SetState(GameState.WaveEnd);
            if (waveEndPanel) waveEndPanel.Show(Wave, Player.Wallet.Coins);
        }

        public void ContinueToNextWave()
        {
            if (State != GameState.WaveEnd) return;
            StartWave(Wave + 1);
        }

        void OnPlayerDied()
        {
            if (State == GameState.GameOver) return;
            spawner.StopWave();
            SetState(GameState.GameOver);
            int completed = Wave - 1;
            bool newRecord = GameSession.SaveRecord(Character, completed);
            if (gameOverPanel) gameOverPanel.Show(Wave, Kills, SurvivalTime, completed, newRecord);
        }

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

        public void RegisterKill(Enemy enemy) => Kills++;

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
    }
}
