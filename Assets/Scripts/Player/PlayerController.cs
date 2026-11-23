using UnityEngine;
using UnityEngine.InputSystem;

namespace Slopocalypse
{
    /// <summary>Free movement on the XZ plane (GDD 12.1). Keys are physical: WASD = ZQSD on AZERTY.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(PlayerStats), typeof(PlayerHealth))]
    [RequireComponent(typeof(PlayerWallet), typeof(WeaponHolder), typeof(PlayerInventory))]
    [RequireComponent(typeof(ItemEffects), typeof(TokenSystem))]
    public class PlayerController : MonoBehaviour
    {
        [Tooltip("Body radius in meters (contact with enemies).")]
        public float radius = 0.4f;

        public PlayerStats Stats { get; private set; }
        public PlayerHealth Health { get; private set; }
        public PlayerWallet Wallet { get; private set; }
        public WeaponHolder Weapons { get; private set; }
        public PlayerInventory Inventory { get; private set; }
        public ItemEffects Effects { get; private set; }
        public TokenSystem Tokens { get; private set; }
        public Vector3 Position => transform.position;
        public Vector3 Velocity => body != null ? body.linearVelocity : Vector3.zero;

        Rigidbody body;
        InputAction moveAction;
        Vector2 moveInput;
        float slowTimer;
        float slowAmount;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            Stats = GetComponent<PlayerStats>();
            Health = GetComponent<PlayerHealth>();
            Wallet = GetComponent<PlayerWallet>();
            Weapons = GetComponent<WeaponHolder>();
            Inventory = GetComponent<PlayerInventory>();
            Effects = GetComponent<ItemEffects>();
            Tokens = GetComponent<TokenSystem>();

            moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");
        }

        void OnEnable() => moveAction.Enable();
        void OnDisable() => moveAction.Disable();
        void OnDestroy() => moveAction.Dispose();

        void Update()
        {
            bool canMove = GameManager.IsPlaying && !Health.IsDead;
            moveInput = canMove ? Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f) : Vector2.zero;
            if (slowTimer > 0f) slowTimer -= Time.deltaTime;
        }

        void FixedUpdate()
        {
            GameManager gm = GameManager.Instance;
            float baseSpeed = gm != null && gm.config != null ? gm.config.playerBaseSpeed : 5.5f;
            float speed = baseSpeed * Stats.SpeedMultiplier;
            if (slowTimer > 0f) speed *= 1f - slowAmount;
            body.linearVelocity = new Vector3(moveInput.x, 0f, moveInput.y) * speed;
        }

        /// <summary>Temporary slow (e.g. grabbed by a Main à Six Doigts).</summary>
        public void ApplySlow(float amount, float duration)
        {
            if (amount <= 0f || duration <= 0f) return;
            slowAmount = Mathf.Max(slowTimer > 0f ? slowAmount : 0f, Mathf.Clamp01(amount));
            slowTimer = Mathf.Max(slowTimer, duration);
        }
    }
}
