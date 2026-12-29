using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(StatSheet))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private InputActionReference moveAction;

    private Rigidbody2D rb;
    private StatSheet stats;
    private Vector2 moveInput;

    public static PlayerController Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody2D>();
        stats = GetComponent<StatSheet>();
    }

    private void OnEnable() => moveAction.action.Enable();
    private void OnDisable() => moveAction.action.Disable();

    private void Update()
    {
        moveInput = moveAction.action.ReadValue<Vector2>();
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = moveInput * stats.MoveSpeed.Value;
    }
}