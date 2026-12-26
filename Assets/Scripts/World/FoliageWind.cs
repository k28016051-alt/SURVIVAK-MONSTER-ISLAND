using UnityEngine;

public class FoliageWind : MonoBehaviour
{
    [SerializeField] private float swayAngle = 3f;
    [SerializeField] private float swaySpeed = 1.2f;
    [SerializeField] private float randomPhase;
    private Quaternion initialRotation;

    private void Awake()
    {
        initialRotation = transform.localRotation;
        if (randomPhase == 0f) randomPhase = Random.Range(0f, 6.28318f);
    }

    private void Update()
    {
        float sway = Mathf.Sin(Time.time * swaySpeed + randomPhase) * swayAngle;
        transform.localRotation = initialRotation * Quaternion.Euler(sway * 0.35f, 0f, sway);
    }
}