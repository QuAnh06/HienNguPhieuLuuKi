using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    [SerializeField] private float moveSpeed = 4f;
    private PlayerControls playerControls;
    private Vector2 movement;
    private Rigidbody2D rb;
    private Animator myAnimator;
    private SpriteRenderer mySpriteRender;
    private bool dashLocked;

    public Vector2 CurrentMovement => movement;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;

        playerControls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
        myAnimator = GetComponent<Animator>();
        mySpriteRender = GetComponent<SpriteRenderer>();
    }

    private void OnEnable() => playerControls.Enable();
    private void OnDisable() => playerControls.Disable();
    private void OnDestroy() => playerControls.Dispose();

    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            movement = Vector2.zero;
            return;
        }

        movement = playerControls.Movement.Move.ReadValue<Vector2>();
        if (movement.sqrMagnitude > 1f) movement.Normalize();
        myAnimator.SetFloat("moveX", movement.x);
        myAnimator.SetFloat("moveY", movement.y);
    }

    private void FixedUpdate()
    {
        if (Time.timeScale == 0f) return;

        AdjustPlayerFacingDirection();
        if (!dashLocked) rb.MovePosition(rb.position + movement * (moveSpeed * Time.fixedDeltaTime));
    }

    public void SetDashLocked(bool locked) => dashLocked = locked;

    private void AdjustPlayerFacingDirection()
    {
        if (Mouse.current == null || Camera.main == null) return;
        Vector2 mousePos = Mouse.current.position.ReadValue();
        Vector3 screen = Camera.main.WorldToScreenPoint(transform.position);
        mySpriteRender.flipX = mousePos.x < screen.x;
    }
}
