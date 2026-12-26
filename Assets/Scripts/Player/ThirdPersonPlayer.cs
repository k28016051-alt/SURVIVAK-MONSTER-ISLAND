using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ThirdPersonPlayer : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private Transform cameraTransform;

    [Header("Crouch")]
    [SerializeField] private float crouchHeight = 1.1f;
    [SerializeField] private float crouchSpeedMultiplier = 0.55f;

    private CharacterController controller;
    private float verticalVelocity;
    private float standingHeight;
    private Vector3 standingCenter;
    private Vector2 mobileMoveInput;
    private bool hasMobileMoveInput;
    private bool isCrouching;

    public bool IsCrouching => isCrouching;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        standingHeight = controller.height;
        standingCenter = controller.center;

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    private void Update()
    {
        Health health = GetComponent<Health>();
        if (health != null && health.IsDead) return;
        if (cameraTransform == null) return;

        Vector2 input;
        if (hasMobileMoveInput)
            input = mobileMoveInput;
        else
            input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));

        input = Vector2.ClampMagnitude(input, 1f);

        Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        Vector3 move = forward * input.y + right * input.x;

        if (move.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(move, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity += gravity * Time.deltaTime;
        float speed = moveSpeed * (isCrouching ? crouchSpeedMultiplier : 1f);
        Vector3 velocity = move * speed;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    // Подключи к этому методу скрипт экранного джойстика.
    public void SetMobileMoveInput(Vector2 input)
    {
        mobileMoveInput = Vector2.ClampMagnitude(input, 1f);
        hasMobileMoveInput = true;
    }

    public void ClearMobileMoveInput()
    {
        mobileMoveInput = Vector2.zero;
    }

    // Подключи к экранной кнопке прыжка.
    public void Jump()
    {
        if (controller.isGrounded && !isCrouching)
            verticalVelocity = Mathf.Sqrt(2f * 2.2f * -gravity);
    }

    // Подключи к экранной кнопке приседания.
    public void ToggleCrouch()
    {
        isCrouching = !isCrouching;
        controller.height = isCrouching ? crouchHeight : standingHeight;
        controller.center = isCrouching
            ? new Vector3(standingCenter.x, crouchHeight * 0.5f, standingCenter.z)
            : standingCenter;
    }
}
