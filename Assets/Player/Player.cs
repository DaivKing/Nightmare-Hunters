using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class Player : MonoBehaviour
{
    [Header("Move")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float crouchSpeedMultiplier = 0.5f;
    [SerializeField] private float groundFriction = 20f;
    [SerializeField] private float momentumFriction = 4f;

    [Header("Look")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 8f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private int maxJumps = 2;

    [Header("Crouch")]
    [SerializeField] private float standingHeight = 2f;
    [SerializeField] private float crouchingHeight = 1f;
    [SerializeField] private float standingCameraY = 1.6f;
    [SerializeField] private float crouchingCameraY = 0.9f;

    [Header("Slide")]
    [SerializeField] private float slideSpeed = 10f;
    [SerializeField] private float slideDuration = 0.6f;
    [SerializeField] private float minSlideSpeed = 3f;
    [SerializeField] private float maxSlideSpeed = 18f;
    [SerializeField] private float slopeSlideAcceleration = 15f;
    [SerializeField] private float slopeCheckDistance = 1f;

    [Header("Ground Check")]
    [SerializeField] private float groundCheckDistance = 0.3f;
    [SerializeField] private float groundStickForce = 4f;
    [SerializeField] private float slideGroundCheckDistance = 0.6f;
    [SerializeField] private float slideStickForce = 12f;
    [SerializeField] private LayerMask groundMask = ~0;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 15f;
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float dashCooldown = 1f;

    private CharacterController controller;
    private float pitch;
    private float verticalVelocity;
    private int jumpsUsed;
    private bool isGrounded;

    private bool isCrouching;
    private bool isSliding;
    private float slideTimer;
    private Vector3 slideDirection;
    private float currentSlideSpeed;
    private Vector3 currentHorizontalVelocity;

    private bool isDashing;
    private bool dashStartedGrounded;
    private float dashTimer;
    private float dashCooldownTimer;
    private Vector3 dashDirection;

    // Quando true, outro sistema (ex: gancho da foice) está movendo o player
    // via CharacterController diretamente - o Player para de aplicar sua própria lógica de movimento.
    public bool IsGrappling { get; set; }

    // Leitura pra outros scripts (ex: head bob da câmera, efeitos de velocidade) sem expor os campos internos.
    public bool IsGrounded => isGrounded;
    public bool IsSliding => isSliding;
    public bool IsDashing => isDashing;
    public Vector3 HorizontalVelocity => currentHorizontalVelocity;
    public float CurrentCameraBaseY => isCrouching ? crouchingCameraY : standingCameraY;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        controller.height = standingHeight;
        controller.center = new Vector3(0f, standingHeight / 2f, 0f);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        bool wasGrounded = isGrounded;
        isGrounded = CheckGrounded();

        HandleLook();

        if (IsGrappling)
        {
            return;
        }

        // Aterrissou agachado (ex: caiu segurando Ctrl no ar) -> desliza automaticamente.
        if (!wasGrounded && isGrounded && isCrouching && !isSliding)
        {
            StartLandingSlide();
        }

        HandleCrouchAndSlide();
        HandleDash();

        bool jumpedThisFrame = UpdateVerticalVelocity();
        UpdateHorizontalVelocity(jumpedThisFrame);

        Vector3 finalMove = currentHorizontalVelocity + Vector3.up * verticalVelocity;
        controller.Move(finalMove * Time.deltaTime);
    }

    // Chamado por quem assumiu o controle externo (ex: gancho) quando devolve o controle ao Player.
    // Permite passar uma velocidade (ex: momentum do puxão) em vez de sempre zerar tudo.
    public void SetVelocityForExternalControl(Vector3 horizontalVelocity, float verticalVelocityValue)
    {
        currentHorizontalVelocity = horizontalVelocity;
        verticalVelocity = verticalVelocityValue;
    }

    // Verdadeiro enquanto algo (slide ou dash no chão) precisa de tolerância extra
    // pra não descolar do chão em rampas.
    bool IsGroundHugging()
    {
        return isSliding || (isDashing && dashStartedGrounded);
    }

    bool CheckGrounded()
    {
        float tolerance = IsGroundHugging() ? slideGroundCheckDistance : groundCheckDistance;
        Vector3 origin = transform.position + Vector3.up * (controller.radius + 0.05f);
        float castDistance = controller.radius + tolerance;
        return Physics.SphereCast(origin, controller.radius * 0.9f, Vector3.down, out _, castDistance, groundMask, QueryTriggerInteraction.Ignore);
    }

    void HandleLook()
    {
        Vector2 mouseDelta = Mouse.current.delta.ReadValue() * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseDelta.x);

        pitch = Mathf.Clamp(pitch - mouseDelta.y, minPitch, maxPitch);
        cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    Vector2 ReadMoveInput()
    {
        Vector2 input = Vector2.zero;
        Keyboard keyboard = Keyboard.current;

        if (keyboard.wKey.isPressed) input.y += 1f;
        if (keyboard.sKey.isPressed) input.y -= 1f;
        if (keyboard.dKey.isPressed) input.x += 1f;
        if (keyboard.aKey.isPressed) input.x -= 1f;

        return input;
    }

    Vector3 ComputeHorizontalMove()
    {
        Vector2 input = ReadMoveInput();
        Vector3 direction = (transform.right * input.x + transform.forward * input.y).normalized;
        float speed = isCrouching ? moveSpeed * crouchSpeedMultiplier : moveSpeed;
        return direction * speed;
    }

    void UpdateHorizontalVelocity(bool jumpedThisFrame)
    {
        if (isSliding)
        {
            UpdateSlideSpeed();
            currentHorizontalVelocity = slideDirection * currentSlideSpeed;
            return;
        }

        if (isDashing)
        {
            // O dash só mexe no eixo horizontal - a vertical (gravidade, ou o "grude" em rampa
            // quando começou no chão) continua sendo resolvida em UpdateVerticalVelocity.
            currentHorizontalVelocity = dashDirection * dashSpeed;
            return;
        }

        Vector3 desired = ComputeHorizontalMove();
        bool grounded = isGrounded && !jumpedThisFrame;

        if (grounded)
        {
            bool hasExtraMomentum = currentHorizontalVelocity.magnitude > moveSpeed + 0.1f;

            if (hasExtraMomentum)
            {
                // Separa direção de velocidade: a direção segue o input imediatamente (permite virar
                // livremente), mas a velocidade (magnitude) só cai aos poucos, via momentumFriction.
                float speed = Mathf.MoveTowards(currentHorizontalVelocity.magnitude, desired.magnitude, momentumFriction * Time.deltaTime);
                Vector3 direction = desired.sqrMagnitude > 0.01f ? desired.normalized : currentHorizontalVelocity.normalized;
                currentHorizontalVelocity = direction * speed;
            }
            else
            {
                currentHorizontalVelocity = Vector3.MoveTowards(currentHorizontalVelocity, desired, groundFriction * Time.deltaTime);
            }

            return;
        }

        if (currentHorizontalVelocity.sqrMagnitude < 0.01f)
        {
            currentHorizontalVelocity = desired;
            return;
        }

        // No ar: mantém o momentum, a menos que o input aponte na direção oposta ao movimento atual.
        bool movingOpposite = desired.sqrMagnitude > 0.01f &&
            Vector3.Dot(desired.normalized, currentHorizontalVelocity.normalized) < -0.1f;

        if (movingOpposite)
        {
            currentHorizontalVelocity = desired;
        }
    }

    void UpdateSlideSpeed()
    {
        if (Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out RaycastHit hit, slopeCheckDistance))
        {
            // Projeta a direção do deslize no plano do chão pra saber se essa direção sobe ou desce.
            Vector3 slopeDirection = Vector3.ProjectOnPlane(slideDirection, hit.normal).normalized;

            // slopeDirection.y > 0 = subindo (perde velocidade), < 0 = descendo (ganha velocidade).
            float slopeFactor = -slopeDirection.y;
            currentSlideSpeed += slopeFactor * slopeSlideAcceleration * Time.deltaTime;
            currentSlideSpeed = Mathf.Clamp(currentSlideSpeed, minSlideSpeed, maxSlideSpeed);
        }
    }

    void HandleCrouchAndSlide()
    {
        bool crouchHeld = Keyboard.current.leftCtrlKey.isPressed;

        if (isSliding)
        {
            slideTimer -= Time.deltaTime;
            if (slideTimer <= 0f)
            {
                isSliding = false;
                SetCrouch(crouchHeld);
                Debug.Log("Deslize terminado");
            }
            return;
        }

        if (crouchHeld && !isCrouching)
        {
            Vector2 input = ReadMoveInput();
            bool isMoving = input.sqrMagnitude > 0.01f;

            if (isMoving && isGrounded)
            {
                StartSlide((transform.right * input.x + transform.forward * input.y).normalized);
                return;
            }
        }

        if (crouchHeld != isCrouching)
        {
            SetCrouch(crouchHeld);
            Debug.Log(crouchHeld ? "Agachado" : "Levantou");
        }
    }

    void StartSlide(Vector3 direction)
    {
        isSliding = true;
        slideTimer = slideDuration;
        slideDirection = direction;
        currentSlideSpeed = slideSpeed;
        SetCrouch(true);
        Debug.Log("Deslize iniciado");
    }

    void StartLandingSlide()
    {
        Vector2 input = ReadMoveInput();
        Vector3 direction;

        if (input.sqrMagnitude > 0.01f)
        {
            direction = (transform.right * input.x + transform.forward * input.y).normalized;
        }
        else if (currentHorizontalVelocity.sqrMagnitude > 0.01f)
        {
            direction = currentHorizontalVelocity.normalized;
        }
        else
        {
            direction = transform.forward;
        }

        StartSlide(direction);
    }

    void HandleDash()
    {
        dashCooldownTimer -= Time.deltaTime;

        if (isDashing)
        {
            dashTimer -= Time.deltaTime;
            if (dashTimer <= 0f)
            {
                isDashing = false;
                Debug.Log("Dash terminado");
            }
            return;
        }

        if (Keyboard.current.leftShiftKey.wasPressedThisFrame && dashCooldownTimer <= 0f)
        {
            Vector2 input = ReadMoveInput();
            Vector3 direction = input.sqrMagnitude > 0.01f
                ? (transform.right * input.x + transform.forward * input.y).normalized
                : transform.forward;

            isDashing = true;
            dashTimer = dashDuration;
            dashCooldownTimer = dashCooldown;
            dashDirection = direction;
            dashStartedGrounded = isGrounded;

            if (isSliding)
            {
                isSliding = false;
                SetCrouch(Keyboard.current.leftCtrlKey.isPressed);
                Debug.Log("Deslize cancelado pelo dash");
            }

            Debug.Log(dashStartedGrounded ? "Dash executado (chão)" : "Dash executado (ar)");
        }
    }

    void SetCrouch(bool crouch)
    {
        isCrouching = crouch;
        controller.height = crouch ? crouchingHeight : standingHeight;
        controller.center = new Vector3(0f, controller.height / 2f, 0f);

        Vector3 camPos = cameraTransform.localPosition;
        camPos.y = crouch ? crouchingCameraY : standingCameraY;
        cameraTransform.localPosition = camPos;
    }

    bool UpdateVerticalVelocity()
    {
        bool jumped = false;

        if (isGrounded)
        {
            // Só reaplica a força de grude se ele não estiver subindo (pulando) -
            // senão o grude cancela o pulo no frame seguinte, antes do personagem descolar do chão.
            if (verticalVelocity <= 0f)
            {
                verticalVelocity = IsGroundHugging() ? -slideStickForce : -groundStickForce;
            }
            jumpsUsed = 0;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame && jumpsUsed < maxJumps)
        {
            if (isSliding)
            {
                isSliding = false;
                SetCrouch(Keyboard.current.leftCtrlKey.isPressed);
                Debug.Log("Deslize cancelado pelo pulo (momentum mantido)");
            }

            verticalVelocity = jumpForce;
            jumpsUsed++;
            jumped = true;
            Debug.Log(jumpsUsed == 1 ? "Pulo executado" : $"Pulo duplo executado (uso {jumpsUsed}/{maxJumps})");
        }

        return jumped;
    }
}
