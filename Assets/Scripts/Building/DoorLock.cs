using UnityEngine;

public class DoorLock : MonoBehaviour
{
    [Header("Код замка")]
    [SerializeField] private string accessCode = "2580";

    [Header("Дверь")]
    [SerializeField] private Transform doorPivot;
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float animationSpeed = 5f;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private bool isOpen;
    private bool hasBeenInitialized;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        if (doorPivot == null)
            doorPivot = transform;

        closedRotation = doorPivot.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
        hasBeenInitialized = true;
    }

    private void Update()
    {
        if (!hasBeenInitialized || doorPivot == null)
            return;

        Quaternion target = isOpen ? openRotation : closedRotation;
        doorPivot.localRotation = Quaternion.Slerp(
            doorPivot.localRotation,
            target,
            animationSpeed * Time.deltaTime);
    }

    public bool TryUnlock(string enteredCode)
    {
        if (string.IsNullOrEmpty(accessCode) || accessCode.Length != 4)
        {
            Debug.LogWarning("Код двери должен состоять ровно из четырёх символов.");
            return false;
        }

        if (enteredCode != accessCode)
        {
            Debug.Log("Неверный код двери.");
            return false;
        }

        isOpen = true;
        Debug.Log("Дверь открыта.");
        return true;
    }

    public void SetOpenForLoad(bool open)
    {
        isOpen = open;
        if (doorPivot != null && hasBeenInitialized)
            doorPivot.localRotation = open ? openRotation : closedRotation;
    }

    public void Lock()
    {
        isOpen = false;
    }

    public void ToggleOpen()
    {
        isOpen = !isOpen;
    }

    public void SetAccessCode(string newCode)
    {
        if (string.IsNullOrEmpty(newCode) || newCode.Length != 4)
        {
            Debug.LogWarning("Новый код должен состоять из четырёх символов.");
            return;
        }

        for (int i = 0; i < newCode.Length; i++)
        {
            if (!char.IsDigit(newCode[i]))
            {
                Debug.LogWarning("Код должен содержать только цифры.");
                return;
            }
        }

        accessCode = newCode;
    }
}
