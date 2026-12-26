using UnityEngine;

// Связывает скорость существа с Animator. Названия параметров задаются в Inspector.
[RequireComponent(typeof(Animator))]
public class CreatureAnimationDriver : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private string speedParameter = "Speed";
    [SerializeField] private string groundedParameter = "Grounded";
    [SerializeField] private float speedDampTime = 0.12f;
    [SerializeField] private float movementThreshold = 0.02f;
    private Vector3 previousPosition;

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        previousPosition = transform.position;
    }

    private void Update()
    {
        if (animator == null) return;
        Vector3 delta = transform.position - previousPosition;
        delta.y = 0f;
        float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        previousPosition = transform.position;
        if (!string.IsNullOrEmpty(speedParameter))
            animator.SetFloat(speedParameter, speed, speedDampTime, Time.deltaTime);
        if (!string.IsNullOrEmpty(groundedParameter))
            animator.SetBool(groundedParameter, Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, 0.5f));
    }

    public void TriggerAttack(string parameter = "Attack")
    {
        if (animator != null && !string.IsNullOrEmpty(parameter)) animator.SetTrigger(parameter);
    }

    public void TriggerDeath(string parameter = "Death")
    {
        if (animator != null && !string.IsNullOrEmpty(parameter)) animator.SetTrigger(parameter);
    }
}
