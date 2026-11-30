
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Camera")]
    public Camera playerCamera;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 9f;
    [SerializeField] private float jumpPower = 5f;
    [SerializeField] private float gravity = 10f;
    [SerializeField] private float defaultHeight = 2f;

    [Header("Crouch")]
    [SerializeField] private Transform cameraHeightTarget;
    [SerializeField] private KeyCode crouchKey = KeyCode.C;
    [SerializeField] private float crouchHeight = 1f;
    [SerializeField] private float crouchSpeed = 2.5f;
    [SerializeField] private float crouchTransitionSpeed = 4f;

    public bool IsCrouching { get; private set; }
    private float standingCameraY;

    [Header("Footsteps")]
    [SerializeField] private float walkFootstepInterval = 0.5f;
    [SerializeField] private float runFootstepInterval = 0.3f;
    [SerializeField] private float crouchFootstepInterval = 0.8f;


    private float footstepTimer;

    [Header("Mouse Look")]
    [SerializeField] private float lookSpeed = 2f;
    [SerializeField] private float lookXLimit = 45f;

    [Header("Stamina")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaDrain = 20f;
    [SerializeField] private float staminaRegen = 15f;
    [SerializeField] private float regenDelay = 1.5f;

    [Header("Stamina UI")]
    [SerializeField] private Slider staminaSlider;
    [SerializeField] private CanvasGroup staminaCanvasGroup;

    [Header("Stamina UI Fade")]
    [SerializeField] private float fadeSpeed = 3f;

    private float targetAlpha = 0f;

    private float currentStamina;
    private float regenTimer;

    private Vector3 moveDirection = Vector3.zero;
    private float rotationX = 0f;

    private CharacterController characterController;
    private bool canMove = true;

    public float CurrentStamina => currentStamina;
    public float MaxStamina => maxStamina;

    private float ignoreLookUntil;

    void Start()
    {
        characterController = GetComponent<CharacterController>();

        currentStamina = maxStamina;

        if(staminaCanvasGroup != null)
        {
            staminaCanvasGroup.alpha = 0f;
        }

        if (staminaSlider != null)
        {
            staminaSlider.minValue = 0f;
            staminaSlider.maxValue = maxStamina;
            staminaSlider.value = currentStamina;
        }

        characterController.height = defaultHeight;

        if (cameraHeightTarget == null && playerCamera != null)
            cameraHeightTarget = playerCamera.transform;

        if (cameraHeightTarget != null)
            standingCameraY = cameraHeightTarget.localPosition.y;
    }

    void Update()
    {
        HandleMovement();
        HandleCrouchHeight();
        HandleStamina();
        HandleFootsteps();

        UpdateStaminaUI();
        UpdateStaminaFade();
        HandleMouseLook();
    }

    public void SetControlEnabled(bool enabled)
    {
        canMove = enabled;
        ignoreLookUntil = Time.unscaledTime + 0.3f;

        if (enabled)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void HandleMovement()
    {
        IsCrouching = canMove && Input.GetKey(crouchKey);

        Vector3 forward = transform.TransformDirection(Vector3.forward);
        Vector3 right = transform.TransformDirection(Vector3.right);

        bool isRunning =
            Input.GetKey(KeyCode.LeftShift) &&
            currentStamina > 0f &&
            canMove &&
            !IsCrouching;

        float currentSpeed = IsCrouching ? crouchSpeed : (isRunning ? runSpeed : walkSpeed);

        float curSpeedX = canMove
            ? currentSpeed * Input.GetAxis("Vertical")
            : 0f;

        float curSpeedY = canMove
            ? currentSpeed * Input.GetAxis("Horizontal")
            : 0f;

        float movementDirectionY = moveDirection.y;

        moveDirection = (forward * curSpeedX) + (right * curSpeedY);
        
        if (Input.GetButton("Jump") && canMove && !IsCrouching &&
            characterController.isGrounded)
        {
            moveDirection.y = jumpPower;
        }
        else
        {
            moveDirection.y = movementDirectionY;
        }

        if (!characterController.isGrounded)
        {
            moveDirection.y -= gravity * Time.deltaTime;
        }

        characterController.Move(moveDirection * Time.deltaTime);
    }

    void HandleCrouchHeight()
    {
        float targetHeight = IsCrouching ? crouchHeight : defaultHeight;

        float newHeight = Mathf.MoveTowards(
            characterController.height,
            targetHeight,
            crouchTransitionSpeed * Time.deltaTime
        );

        float delta = newHeight - characterController.height;

        if (Mathf.Abs(delta) > 0.0001f)
        {
            characterController.height = newHeight;

            Vector3 center = characterController.center;
            center.y += delta * 0.5f;
            characterController.center = center;
        }

        if (cameraHeightTarget != null)
        {
            Vector3 camPos = cameraHeightTarget.localPosition;
            camPos.y = standingCameraY - (defaultHeight - characterController.height);
            cameraHeightTarget.localPosition = camPos;
        }
    }

    void HandleStamina()
    {
        bool isMoving =
            Mathf.Abs(Input.GetAxis("Vertical")) > 0.1f ||
            Mathf.Abs(Input.GetAxis("Horizontal")) > 0.1f;

        bool isSprinting =
            Input.GetKey(KeyCode.LeftShift) &&
            isMoving &&
            canMove &&
            currentStamina > 0f &&
            !IsCrouching;

        if (isSprinting)
        {
            currentStamina -= staminaDrain * Time.deltaTime;
            regenTimer = regenDelay;

            targetAlpha = 1f;
        }
        else
        {
            if (regenTimer > 0f)
            {
                regenTimer -= Time.deltaTime;
            }
            else
            {
                currentStamina += staminaRegen * Time.deltaTime;
            }

            if (currentStamina >= maxStamina)
            {
                targetAlpha = 0f;
            }
        }

        currentStamina = Mathf.Clamp(
            currentStamina,
            0f,
            maxStamina
        );
    }

    void UpdateStaminaUI()
    {
        if (staminaSlider != null)
        {
            staminaSlider.value = currentStamina;
        }
    }

    void UpdateStaminaFade()
    {
        if (staminaCanvasGroup == null)
            return;

        staminaCanvasGroup.alpha = Mathf.MoveTowards(
            staminaCanvasGroup.alpha,
            targetAlpha,
            fadeSpeed * Time.deltaTime
        );
    }

    void HandleMouseLook()
    {
        if (!canMove) return;

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (Input.GetMouseButtonDown(0))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            return;
        }

        if (Time.unscaledTime < ignoreLookUntil) return;

        float rawX = Input.GetAxis("Mouse X");
        float rawY = Input.GetAxis("Mouse Y");

        if (Mathf.Abs(rawX) > 15f || Mathf.Abs(rawY) > 15f) return;

        float mouseX = rawX * lookSpeed;
        float mouseY = rawY * lookSpeed;

        rotationX -= mouseY;
        rotationX = Mathf.Clamp(rotationX, -lookXLimit, lookXLimit);

        playerCamera.transform.localRotation =
            Quaternion.Euler(rotationX, 0f, 0f);

        transform.Rotate(Vector3.up * mouseX);
    }

    void HandleFootsteps()
    {
        if (!canMove)
        {
            footstepTimer = 0f;
            return;
        }

        if (!characterController.isGrounded)
        {
            footstepTimer = 0f;
            return;
        }

        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        bool isMoving =
            Mathf.Abs(horizontal) > 0.1f ||
            Mathf.Abs(vertical) > 0.1f;

        if (!isMoving)
        {
            footstepTimer = 0f;
            return;
        }

        bool isRunning =
            Input.GetKey(KeyCode.LeftShift) &&
            currentStamina > 0f &&
            !IsCrouching;

        float interval;

        if (IsCrouching)
        {
            interval = crouchFootstepInterval;
        }
        else if (isRunning)
        {
            interval = runFootstepInterval;
        }
        else
        {
            interval = walkFootstepInterval;
        }

        footstepTimer += Time.deltaTime;

        if (footstepTimer >= interval)
        {
            footstepTimer = 0f;

            SoundEffectManager.PlaySound("PlayerFootstep");
        }
    }
}
