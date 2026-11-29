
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
    }

    void Update()
    {
        HandleMovement();
        HandleStamina();
        UpdateStaminaUI();
        UpdateStaminaFade();
        HandleMouseLook();
    }

    public void SetControlEnabled(bool enabled)
    {
        canMove = enabled;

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
        Vector3 forward = transform.TransformDirection(Vector3.forward);
        Vector3 right = transform.TransformDirection(Vector3.right);

        bool isRunning =
            Input.GetKey(KeyCode.LeftShift) &&
            currentStamina > 0f &&
            canMove;

        float currentSpeed = isRunning ? runSpeed : walkSpeed;

        float curSpeedX = canMove
            ? currentSpeed * Input.GetAxis("Vertical")
            : 0f;

        float curSpeedY = canMove
            ? currentSpeed * Input.GetAxis("Horizontal")
            : 0f;

        float movementDirectionY = moveDirection.y;

        moveDirection = (forward * curSpeedX) + (right * curSpeedY);

        if (Input.GetButton("Jump") && canMove &&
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
        else
        {
            characterController.height = defaultHeight;
        }

        characterController.Move(moveDirection * Time.deltaTime);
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
            currentStamina > 0f;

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

        float mouseX = Input.GetAxis("Mouse X") * lookSpeed;
        float mouseY = Input.GetAxis("Mouse Y") * lookSpeed;

        rotationX -= mouseY;
        rotationX = Mathf.Clamp(rotationX, -lookXLimit, lookXLimit);

        playerCamera.transform.localRotation =
            Quaternion.Euler(rotationX, 0f, 0f);

        transform.Rotate(Vector3.up * mouseX);
    }
}
