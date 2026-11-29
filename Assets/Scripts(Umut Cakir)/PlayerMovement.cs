using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UIElements.Experimental;

public class PlayerMovement : MonoBehaviour, IPlayerActor
{
    #region Variables
    public static PlayerMovement Instance;
    public Rigidbody2D rb;

    [SerializeField]
    private Animator animator;
    [SerializeField]
    private float walkThreshold = 0.1f;
    public bool Facing = true;
    public float duration;
    public GameObject player;
    public GameObject SpawnPoint;


    [SerializeField]
    private UnityEvent OnDie;
    [SerializeField]
    [Header("Movement")]
    private float moveSpeed = 5f;
    float horizontalMovement;
    [Header("Jumping")]
    [SerializeField]
    private float jumpPower = 5;
    [SerializeField] 
    private float jumpCutMultiplier = 0.5f; //Fraction of upward velocity kept on early release
    private bool canJump = true;
    private bool isJumping;
    [Header("Dashing")]
    [SerializeField]
    private float dashSpeed= 10f;
    [SerializeField]
    private float dashDuration = 0.1f;
    [SerializeField]
    private float dashCooldown = 0.1f;
    bool isDashing = false;
    bool canDash = true;
    TrailRenderer trailRenderer;
    [Header("Using")]
    private bool isPushing = false;
    [SerializeField] private float checkDistance = 1.2f;
    [SerializeField] private float normalGravityScale = 1.2f;
    [SerializeField] private LayerMask boxLayer;
    [SerializeField] private LayerMask interactableLayer;

    private MovableBox currentBox;
    private bool isUsing;
    [SerializeField]
    private bool isDead;
    bool yercekimiTersMi = false;
    

    // ---------- IPlayerActor (harita mekanikleri bunları kullanıyor) ----------
    private Vector3 spawnPos;
    Rigidbody2D IPlayerActor.Body => rb;
    bool IPlayerActor.IsDashing => isDashing;
    int IPlayerActor.Facing => Facing ? 1 : -1;      // mekanikler +1 / -1 bekliyor, bool Facing aynen duruyor
    public event System.Action OnDash;               // dash başlayınca invoke ediliyor (Fan kullanıyor)
    // Die() ve FlipDirection() zaten public, interface'i otomatik karşılıyor

    private void OnEnable() => PlaybackState.OnReset += ResetPlayer;
    private void OnDisable() => PlaybackState.OnReset -= ResetPlayer;
    // ---------------------------------------------------------------------------

    [Header("ToggleMove")]
    private bool isToggleMoving;
    private float toggleMoveDirection = 1f;
    [Header("Waiting")]
    private bool isWaiting;
    #endregion
    private void Awake()
    {
        
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // 3. İlk ve tek kopya olarak kendini ata
        Instance = this;
    }
    private void Start()
    {
        
        trailRenderer = GetComponent<TrailRenderer>();
        spawnPos = transform.position;
        SyncFacingWithBool();
    }
    private void Update()
    {
        duration = Facing ? 0f : -1f;
        if (isDead)
        {
            return;
        }
        if (isDashing)
        {
            return;
        }
        rb.linearVelocity = new Vector2(horizontalMovement * moveSpeed, rb.linearVelocity.y);

        bool isWalking = !isUsing && Mathf.Abs(horizontalMovement) > walkThreshold;
        animator.SetBool("isWalking", isWalking);
        animator.SetBool("isJumping", isJumping);
        animator.SetBool("isPushing", isPushing);   
        // Debug.Log("isPushing: " + isPushing);   // her frame console'u dolduruyordu

    }

    private void FixedUpdate()
    {
        if (!isUsing)
        {
            StopCurrentBox();
            isPushing = false;
            return;
        }

        Vector2 dir = Facing ? Vector2.right : Vector2.left;
        Debug.Log(dir);
        RaycastHit2D hit = Physics2D.Raycast(transform.position, dir, checkDistance, boxLayer);

        if (hit.collider != null && hit.collider.TryGetComponent<MovableBox>(out MovableBox box) && Mathf.Abs(horizontalMovement) > 0.01f)
        {
            currentBox = box;
            currentBox.Push(horizontalMovement);
            isPushing=true;
        }
        else
        {
            StopCurrentBox();
            isPushing = false;
        }
    }
    #region Mechanics
    public void SetMoveInput(float x)
    {
        horizontalMovement = x;

        if (!isUsing)
        {
            if (horizontalMovement > 0.01f && !Facing)
            {
                FlipDirection();
            }
            else if (horizontalMovement < -0.01f && Facing)
            {
                FlipDirection();
            }
        }
    }

    public void ToggleMove()
    {
        if (isDead)
        {
            return;
        }

        if (isToggleMoving)
        {
            isToggleMoving = false;
            SetMoveInput(0f);
        }
        else
        {
            isToggleMoving = true;
            float dir = toggleMoveDirection;
            SetMoveInput(dir);
        }
    }

    public void ToggleMoveInDirection(float direction)
    {
        if (isDead)
        {
            return;
        }

        if (isToggleMoving && Mathf.Approximately(toggleMoveDirection, direction))
        {
            isToggleMoving = false;
            SetMoveInput(0f);
        }
        else
        {
            toggleMoveDirection = Mathf.Sign(direction);
            isToggleMoving = true;
            SetMoveInput(toggleMoveDirection);
        }
    }

    public void ToggleWait()
    {
        SetWaiting(!isWaiting);
    }
    public void GravityArti()
    {
        yercekimiTersMi = false;
        rb.gravityScale = Mathf.Abs(normalGravityScale);

        // Karakterin görselini düzelt (Y eksenini pozitif yap)
        Vector3 olcek = transform.localScale;
        olcek.y = Mathf.Abs(olcek.y);
        transform.localScale = olcek;
    }

    // 2. Yerçekimini Tersine (Yukarı Doğru) Çeviren Fonksiyon
    public void GravityEksi()
    {
        yercekimiTersMi = true;
        rb.gravityScale = -Mathf.Abs(normalGravityScale);

        // Karakteri tavanda yürüyecek şekilde baş aşağı çevir
        Vector3 olcek = transform.localScale;
        olcek.y = -Mathf.Abs(olcek.y);
        transform.localScale = olcek;
    }
    public void SetWaiting(bool waitingState)
    {
        isWaiting = waitingState;

        if (isWaiting)
        {
            horizontalMovement = 0f;
            isUsing = false;
            isPushing = false;
            StopCurrentBox();
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    public void TriggerDash()
    {
        if (!isDead && canDash && !isDashing)
        {
            StartCoroutine(DashCoroutine());
        }
    }

    public void SetUsing(bool usingState)
    {
        if (usingState)
        {
            isUsing = true;
            InteractIfPossible();
        }
        else
        {
            isUsing = false;
            isPushing = false;
            StopCurrentBox();
        }
    }

    public void StartJump()
    {
        if (!isDead && canJump)
        {
            canJump = false;
            isJumping = true;
            rb.AddForce(Vector2.up * jumpPower, ForceMode2D.Impulse);
        }
    }

    public void CancelJump()
    {
        if (isJumping && rb.linearVelocity.y > 0f)
        {
            isJumping = false;
            rb.AddForce(Vector2.down * (rb.linearVelocity.y * (1f - jumpCutMultiplier) * rb.mass), ForceMode2D.Impulse);
        }
    }
    #endregion
    #region Input System Callbacks
    public void Move(InputAction.CallbackContext context)
    {
        SetMoveInput(context.ReadValue<Vector2>().x);
    }
    public void Dash(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            TriggerDash();
        }
    }

    public void Use(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            SetUsing(true);
        }
        else if (context.canceled)
        {
            SetUsing(false);
        }
    }
    public void Jump(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            StartJump();
        }
        else if (context.canceled)
        {
            CancelJump();
        }
    }
    #endregion
    public void Die()
    {
        if (isDead)
        {
            return;
        }
        isDead = true;
        animator.SetBool("isDead", isDead);
        horizontalMovement = 0f;
        isUsing = false;
        StopCurrentBox();
        rb.linearVelocity = Vector2.zero;
        OnDie?.Invoke();
    }

    // PlaybackState.ResetMap() çağrılınca karakteri başlangıç noktasına döndürür
    public void ResetPlayer()
    {

        StopAllCoroutines();
        isDead = false;
        isDashing = false;
        canDash = true;
        canJump = true;
        isJumping = false;
        isUsing = false;
        isPushing = false;
        horizontalMovement = 0f;
        StopCurrentBox();
        rb.linearVelocity = Vector2.zero;
        rb.position = spawnPos;
        transform.position = spawnPos;
        Facing = true;
        gameObject.transform.position = SpawnPoint.transform.position;
        SyncFacingWithBool();
        if (trailRenderer != null)
        {
            trailRenderer.emitting = false;
            trailRenderer.Clear();
        }
        animator.SetBool("isDashing", false);
    }

    public void FlipDirection()
    {
        Facing = !Facing;
        SyncFacingWithBool();
    }

    private void SyncFacingWithBool()
    {
        Vector3 scale = transform.localScale;
        scale.x = Facing ? Mathf.Abs(scale.x) : -Mathf.Abs(scale.x);
        transform.localScale = scale;
    }
    private IEnumerator DashCoroutine()
    {
        canDash = false;
        isDashing = true;
        OnDash?.Invoke();                               // Fan karakteri bırakıyor
        animator.SetBool("isDashing", isDashing);
        trailRenderer.emitting = true;
        float dashdirection = Facing ? 1f : -1f;
        rb.linearVelocity=new Vector2(dashdirection * dashSpeed,rb.linearVelocity.y);//Dash movement
        // Debug.Log("Çalışıyor");
        yield return new WaitForSeconds(dashDuration);
        rb.linearVelocity=new Vector2(0f,rb.linearVelocity.y);//Reset horizontal velocity after dash
        isDashing=false;
        animator.SetBool("isDashing", isDashing);
        trailRenderer.emitting = false;
        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }
    private void InteractIfPossible()
    {
        Collider2D hit = Physics2D.OverlapCircle(transform.position, checkDistance, interactableLayer);

        if (hit != null && hit.TryGetComponent<IInteractable>(out IInteractable item))
        {
            item.Interact(gameObject);
        }

    }

    private void StopCurrentBox()
    {
        if (currentBox != null)
        {
            currentBox.Stop();
            currentBox = null;
        }
    }
    private void OnCollisionEnter2D(Collision2D collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                canJump = true;
                isJumping = false;
                break;
            }
        }
    }
}