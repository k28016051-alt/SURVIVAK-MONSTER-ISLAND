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

    [Header("Swimming")]
    [SerializeField, Min(0.1f)] private float swimSpeed = 2.8f;
    [SerializeField, Min(0.1f)] private float swimVerticalSpeed = 2.2f;
    [SerializeField, Min(0f)] private float swimBuoyancy = 0.15f;

    private CharacterController controller;
    private float verticalVelocity;
    private float standingHeight;
    private Vector3 standingCenter;
    private Vector2 mobileMoveInput;
    private bool hasMobileMoveInput;
    private bool isCrouching;
    private bool isSwimming;
    private float swimVerticalInput;

    public bool IsCrouching => isCrouching;
    public bool IsSwimming => isSwimming;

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

        Vector3 velocity;
        if (isSwimming)
        {
            float swimSpeedNow = swimSpeed * (isCrouching ? crouchSpeedMultiplier : 1f);
            verticalVelocity = Mathf.MoveTowards(verticalVelocity,
                swimVerticalInput * swimVerticalSpeed + swimBuoyancy, Time.deltaTime * 5f);
            velocity = move * swimSpeedNow;
            velocity.y = verticalVelocity;
        }
        else
        {
            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;

            verticalVelocity += gravity * Time.deltaTime;
            float speed = moveSpeed * (isCrouching ? crouchSpeedMultiplier : 1f);
            velocity = move * speed;
            velocity.y = verticalVelocity;
        }

        controller.Move(velocity * Time.deltaTime);
    }

    public void SetMobileMoveInput(Vector2 input)
    {
        mobileMoveInput = Vector2.ClampMagnitude(input, 1f);
        hasMobileMoveInput = true;
    }

    public void ClearMobileMoveInput()
    {
        mobileMoveInput = Vector2.zero;
        hasMobileMoveInput = false;
    }

    private NetworkPlayerAuthority ResolveNetworkAuthority()
    {
        NetworkPlayerAuthority authority = GetComponent<NetworkPlayerAuthority>();
        if (authority != null && authority.IsSpawned) return authority;
        Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
        if (manager != null && manager.IsClient && manager.LocalClient != null && manager.LocalClient.PlayerObject != null)
            return manager.LocalClient.PlayerObject.GetComponent<NetworkPlayerAuthority>();
        return null;
    }

    public void Jump()
    {
        NetworkPlayerAuthority networkAuthority = ResolveNetworkAuthority();
        if (networkAuthority != null && networkAuthority.IsOwner) { networkAuthority.RequestJump(); return; }
        if (isSwimming)
        {
            SwimUp();
            return;
        }

        if (controller.isGrounded && !isCrouching)
            verticalVelocity = Mathf.Sqrt(2f * 2.2f * -gravity);
    }

    public void ToggleCrouch()
    {
        NetworkPlayerAuthority networkAuthority = ResolveNetworkAuthority();
        if (networkAuthority != null && networkAuthority.IsOwner) { networkAuthority.RequestCrouch(); return; }
        isCrouching = !isCrouching;
        controller.height = isCrouching ? crouchHeight : standingHeight;
        controller.center = isCrouching
            ? new Vector3(standingCenter.x, crouchHeight * 0.5f, standingCenter.z)
            : standingCenter;
    }

    public void SetSwimming(bool swimming)
    {
        if (isSwimming == swimming) return;
        isSwimming = swimming;
        swimVerticalInput = 0f;
        if (swimming) verticalVelocity = 0f;
        else verticalVelocity = Mathf.Min(verticalVelocity, -1f);
    }

    // Подключи к экранным кнопкам погружения и всплытия.
    public void SwimUp() { if (isSwimming) swimVerticalInput = 1f; }
    public void SwimDown() { if (isSwimming) swimVerticalInput = -1f; }
    public void StopSwimVertical() { swimVerticalInput = 0f; }
}
