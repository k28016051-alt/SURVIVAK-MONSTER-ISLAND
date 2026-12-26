using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Client-side anomaly detector. Attach to the player root.
/// This is a deterrent and telemetry helper, not authoritative server security.
/// </summary>
[DisallowMultipleComponent]
public class AntiCheatMonitor : MonoBehaviour
{
    [Header("Movement checks")]
    [SerializeField, Min(1f)] private float maxHorizontalSpeed = 12f;
    [SerializeField, Min(1f)] private float maxVerticalSpeed = 18f;
    [SerializeField, Min(2f)] private float teleportDistance = 18f;
    [SerializeField, Min(0.05f)] private float sampleInterval = 0.5f;
    [SerializeField, Min(0f)] private float movementTolerance = 2.5f;

    [Header("Health checks")]
    [SerializeField] private bool checkHealthBounds = true;

    [Header("Response")]
    [SerializeField, Min(1)] private int warningLimit = 5;
    [SerializeField] private bool logWarnings = true;
    [SerializeField] private bool freezeOnWarningLimit = false;

    private readonly Queue<float> recentWarnings = new Queue<float>();
    private Vector3 previousPosition;
    private float sampleTimer;
    private int totalWarnings;
    private bool responseTriggered;

    public int TotalWarnings => totalWarnings;

    private void Awake()
    {
        previousPosition = transform.position;
        sampleTimer = sampleInterval;
    }

    private void Update()
    {
        sampleTimer += Time.unscaledDeltaTime;
        if (sampleTimer < sampleInterval) return;

        float elapsed = Mathf.Max(sampleTimer, 0.01f);
        sampleTimer = 0f;
        CheckMovement(elapsed);
        CheckHealth();
        previousPosition = transform.position;
    }

    private void CheckMovement(float elapsed)
    {
        Vector3 delta = transform.position - previousPosition;
        float horizontalDistance = new Vector2(delta.x, delta.z).magnitude;
        float horizontalSpeed = horizontalDistance / elapsed;
        float verticalSpeed = Mathf.Abs(delta.y) / elapsed;

        if (delta.magnitude > teleportDistance)
            ReportViolation("Резкое перемещение / возможная телепортация");
        else if (horizontalSpeed > maxHorizontalSpeed + movementTolerance)
            ReportViolation("Подозрительно высокая скорость передвижения");
        else if (verticalSpeed > maxVerticalSpeed + movementTolerance)
            ReportViolation("Подозрительно высокая вертикальная скорость");
    }

    private void CheckHealth()
    {
        if (!checkHealthBounds) return;
        Health health = GetComponent<Health>();
        if (health == null || health.IsDead) return;

        if (health.CurrentHealth > health.MaxHealth + 0.1f || health.CurrentHealth < -0.1f)
            ReportViolation("Значение здоровья вне допустимого диапазона");
    }

    /// <summary>Call from trusted gameplay code when an action exceeds its legal rate.</summary>
    public void ReportSuspiciousAction(string reason)
    {
        ReportViolation(string.IsNullOrEmpty(reason) ? "Подозрительное действие" : reason);
    }

    private void ReportViolation(string reason)
    {
        totalWarnings++;
        recentWarnings.Enqueue(Time.unscaledTime);

        while (recentWarnings.Count > 0 && Time.unscaledTime - recentWarnings.Peek() > 30f)
            recentWarnings.Dequeue();

        if (logWarnings)
            Debug.LogWarning($"[SURVIVAK ANTICHEAT] {name}: {reason}. Нарушений: {totalWarnings}", this);

        if (!responseTriggered && recentWarnings.Count >= warningLimit)
        {
            responseTriggered = true;
            Debug.LogWarning($"[SURVIVAK ANTICHEAT] {name}: достигнут лимит предупреждений. Требуется проверка сервером.", this);
            if (freezeOnWarningLimit)
            {
                ThirdPersonPlayer movement = GetComponent<ThirdPersonPlayer>();
                if (movement != null) movement.enabled = false;
            }
        }
    }

    /// <summary>Use after a legitimate server-approved teleport or respawn.</summary>
    public void ResetMovementBaseline()
    {
        previousPosition = transform.position;
        sampleTimer = 0f;
        recentWarnings.Clear();
    }
}
