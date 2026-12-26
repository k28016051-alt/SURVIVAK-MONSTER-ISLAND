using System.Collections;
using UnityEngine;

// Связывает перемещение существа с Animator и даёт проиграться анимации смерти.
// Animator необязателен: существо может работать и без анимационного контроллера.
public class CreatureAnimationDriver : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private string speedParameter = "Speed";
    [SerializeField] private string groundedParameter = "Grounded";
    [SerializeField, Min(0f)] private float speedDampTime = .12f;
    [SerializeField, Min(.1f)] private float deathDisableDelay = 3f;

    private Vector3 previousPosition;
    private bool dying;

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        previousPosition = transform.position;
    }

    private void Update()
    {
        if (dying) return;

        if (animator != null)
        {
            Vector3 delta = transform.position - previousPosition;
            delta.y = 0f;
            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, .0001f);
            if (!string.IsNullOrEmpty(speedParameter))
                animator.SetFloat(speedParameter, speed, speedDampTime, Time.deltaTime);

            if (!string.IsNullOrEmpty(groundedParameter))
                animator.SetBool(groundedParameter,
                    Physics.Raycast(transform.position + Vector3.up * .2f, Vector3.down, .5f));
        }

        previousPosition = transform.position;
    }

    public void TriggerAttack(string parameter = "Attack")
    {
        if (animator != null && !string.IsNullOrEmpty(parameter))
            animator.SetTrigger(parameter);
    }

    public void TriggerDeath(string parameter = "Death")
    {
        if (dying) return;
        dying = true;

        if (animator != null && !string.IsNullOrEmpty(parameter))
            animator.SetTrigger(parameter);

        StartCoroutine(DisableAfterDeath());
    }

    private IEnumerator DisableAfterDeath()
    {
        yield return new WaitForSeconds(deathDisableDelay);
        gameObject.SetActive(false);
    }
}