using UnityEngine;
using UnityEngine.UI;

// Мобильная панель команд питомца. Создайте объект на Canvas и назначьте ссылки в Inspector.
public class PetCommandPanel : MonoBehaviour
{
    [SerializeField] private PetCompanionController pet;
    [SerializeField] private Transform player;
    [SerializeField] private Button followButton;
    [SerializeField] private Button stayButton;
    [SerializeField] private Button defendButton;
    [SerializeField] private Button gatherButton;
    [SerializeField] private Button healthUpgradeButton;
    [SerializeField] private Button damageUpgradeButton;
    [SerializeField] private Button speedUpgradeButton;
    [SerializeField] private Text statusText;

    private void OnEnable()
    {
        Bind(followButton, Follow);
        Bind(stayButton, Stay);
        Bind(defendButton, Defend);
        Bind(gatherButton, Gather);
        Bind(healthUpgradeButton, UpgradeHealth);
        Bind(damageUpgradeButton, UpgradeDamage);
        Bind(speedUpgradeButton, UpgradeSpeed);
        RefreshStatus();
    }

    private void OnDisable()
    {
        Unbind(followButton, Follow);
        Unbind(stayButton, Stay);
        Unbind(defendButton, Defend);
        Unbind(gatherButton, Gather);
        Unbind(healthUpgradeButton, UpgradeHealth);
        Unbind(damageUpgradeButton, UpgradeDamage);
        Unbind(speedUpgradeButton, UpgradeSpeed);
    }

    public void SetPet(PetCompanionController target, Transform owner)
    {
        pet = target;
        player = owner;
        if (pet != null && player != null) pet.Claim(player);
        RefreshStatus();
    }

    private static void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }

    private static void Unbind(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.RemoveListener(action);
    }

    private bool Command(PetCompanionController.Command command)
    {
        bool result = pet != null && pet.SetCommand(command);
        RefreshStatus();
        return result;
    }

    public void Follow() { Command(PetCompanionController.Command.Follow); }
    public void Stay() { Command(PetCompanionController.Command.Stay); }
    public void Defend() { Command(PetCompanionController.Command.Defend); }
    public void Gather() { Command(PetCompanionController.Command.Gather); }
    public void UpgradeHealth() { if (pet != null) pet.UpgradeHealth(); RefreshStatus(); }
    public void UpgradeDamage() { if (pet != null) pet.UpgradeDamage(); RefreshStatus(); }
    public void UpgradeSpeed() { if (pet != null) pet.UpgradeSpeed(); RefreshStatus(); }

    private void RefreshStatus()
    {
        if (statusText == null) return;
        if (pet == null) { statusText.text = "Питомец не выбран"; return; }
        PetProgression p = pet.GetComponent<PetProgression>();
        statusText.text = pet.PetName + " | " + (p != null ? "Уровень " + p.Level + " | Очки " + p.UpgradePoints : "без прокачки");
    }
}
