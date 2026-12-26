using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;

public class DoorKeypad : MonoBehaviour
{
    [Header("Замок двери")]
    [SerializeField] private DoorLock targetDoor;

    [Header("Экран кодового замка")]
    [SerializeField] private Text codeDisplay;
    [SerializeField] private Text messageDisplay;
    [SerializeField] private int codeLength = 4;

    private string enteredCode = "";

    private void OnEnable()
    {
        ClearCode();
        SetMessage("Введи код");
    }

    public void SetTargetDoor(DoorLock door)
    {
        targetDoor = door;
        ClearCode();
        SetMessage("Введи код");
    }

    public void PressDigit(int digit)
    {
        if (digit < 0 || digit > 9 || enteredCode.Length >= codeLength)
            return;

        enteredCode += digit.ToString();
        UpdateDisplay();
        SetMessage("");
    }

    public void Press0() { PressDigit(0); }
    public void Press1() { PressDigit(1); }
    public void Press2() { PressDigit(2); }
    public void Press3() { PressDigit(3); }
    public void Press4() { PressDigit(4); }
    public void Press5() { PressDigit(5); }
    public void Press6() { PressDigit(6); }
    public void Press7() { PressDigit(7); }
    public void Press8() { PressDigit(8); }
    public void Press9() { PressDigit(9); }

    public void ClearCode()
    {
        enteredCode = "";
        UpdateDisplay();
    }

    public void SubmitCode()
    {
        if (targetDoor == null)
        {
            SetMessage("Дверь не выбрана");
            return;
        }

        if (enteredCode.Length != codeLength)
        {
            SetMessage("Введи все четыре цифры");
            return;
        }

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkObject player = NetworkManager.Singleton.LocalClient != null ? NetworkManager.Singleton.LocalClient.PlayerObject : null;
            NetworkObject doorObject = targetDoor.GetComponent<NetworkObject>();
            NetworkBuildingCommands commands = player != null ? player.GetComponent<NetworkBuildingCommands>() : null;
            if (doorObject != null && commands != null)
            {
                commands.RequestDoorUnlock(doorObject, enteredCode);
                SetMessage("Проверка кода сервером...");
                ClearCode();
            }
            else SetMessage("Сетевая дверь не настроена");
            return;
        }

        if (targetDoor.TryUnlock(enteredCode))
        {
            SetMessage("Дверь открыта");
            gameObject.SetActive(false);
        }
        else
        {
            SetMessage("Неверный код");
            ClearCode();
        }
    }

    private void UpdateDisplay()
    {
        if (codeDisplay != null)
            codeDisplay.text = new string('•', enteredCode.Length);
    }

    private void SetMessage(string message)
    {
        if (messageDisplay != null)
            messageDisplay.text = message;
    }
}
