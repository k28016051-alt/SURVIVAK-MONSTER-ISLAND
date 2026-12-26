using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>Мобильные команды для прирученных подводных существ.</summary>
[DisallowMultipleComponent]
public class UnderwaterPetCommandPanel : MonoBehaviour
{
    private Canvas canvas;
    private Text statusText;
    private Transform player;

    private void Awake()
    {
        player = transform;
        CreateInterface();
    }

    private void CreateInterface()
    {
        GameObject canvasObject = new GameObject("UnderwaterPetCommandsCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 145;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("SURVIVAK_EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        statusText = CreateText(canvasObject.transform, "КОМАНДЫ ПОДВОДНЫМ ПИТОМЦАМ",
            new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(650f, 45f), 20);

        CreateButton(canvasObject.transform, "СЛЕДОВАТЬ",
            new Vector2(0.5f, 0f), new Vector2(-220f, 90f), () => SendCommand(UnderwaterCreatureController.PetCommand.Follow));
        CreateButton(canvasObject.transform, "ЖДАТЬ",
            new Vector2(0.5f, 0f), new Vector2(0f, 90f), () => SendCommand(UnderwaterCreatureController.PetCommand.Stay));
        CreateButton(canvasObject.transform, "АТАКОВАТЬ",
            new Vector2(0.5f, 0f), new Vector2(220f, 90f), () => SendCommand(UnderwaterCreatureController.PetCommand.Attack));
    }

    private void SendCommand(UnderwaterCreatureController.PetCommand command)
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkObject playerObject = NetworkManager.Singleton.LocalClient != null
                ? NetworkManager.Singleton.LocalClient.PlayerObject : null;
            NetworkDinosaurTamingCommands networkCommands = playerObject != null
                ? playerObject.GetComponent<NetworkDinosaurTamingCommands>() : null;
            UnderwaterCreatureTaming[] networkPets = FindObjectsByType<UnderwaterCreatureTaming>(FindObjectsSortMode.None);
            int sent = 0;
            if (networkCommands != null)
            {
                foreach (UnderwaterCreatureTaming pet in networkPets)
                {
                    if (pet == null) continue;
                    NetworkObject petObject = pet.GetComponent<NetworkObject>();
                    if (petObject == null) petObject = pet.GetComponentInParent<NetworkObject>();
                    if (petObject == null) continue;
                    networkCommands.RequestPetCommand(petObject, (int)command);
                    sent++;
                }
            }
            if (statusText != null)
                statusText.text = sent > 0 ? "Команды отправлены серверу. Он проверит владельца питомца." :
                    "Сетевые питомцы не найдены";
            return;
        }

        UnderwaterCreatureTaming[] pets = FindObjectsByType<UnderwaterCreatureTaming>(FindObjectsSortMode.None);
        int commanded = 0;
        foreach (UnderwaterCreatureTaming pet in pets)
        {
            if (pet == null || !pet.IsOwnedBy(player)) continue;
            UnderwaterCreatureController controller = pet.GetComponent<UnderwaterCreatureController>();
            if (controller == null) continue;
            controller.SetPetCommand(command);
            commanded++;
        }

        if (statusText != null)
            statusText.text = commanded > 0
                ? "КОМАНДА: " + command + "  |  ПИТОМЦЕВ: " + commanded
                : "У тебя пока нет прирученных подводных питомцев";
    }

    private void CreateButton(Transform parent, string caption, Vector2 anchor,
        Vector2 position, UnityEngine.Events.UnityAction action)
    {
        GameObject obj = new GameObject("PetCommand_" + caption,
            typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(205f, 68f);

        Image image = obj.GetComponent<Image>();
        image.color = new Color(0.08f, 0.25f, 0.32f, 0.95f);
        Button button = obj.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        Text label = CreateText(obj.transform, caption, Vector2.zero, Vector2.zero,
            new Vector2(195f, 62f), 18);
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        label.raycastTarget = false;
    }

    private Text CreateText(Transform parent, string value, Vector2 anchor,
        Vector2 position, Vector2 size, int fontSize)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Text text = obj.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = value;
        text.raycastTarget = false;
        return text;
    }
}
