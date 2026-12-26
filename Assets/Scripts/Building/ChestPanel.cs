using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;

public class ChestPanel : MonoBehaviour
{
    [SerializeField] private StorageChest chest;
    [SerializeField] private Inventory playerInventory;
    [SerializeField] private Text contentsText;
    [SerializeField] private int transferAmount = 10;

    private void OnEnable() { Refresh(); }

    public void SetChest(StorageChest target)
    {
        chest = target;
        Refresh();
    }

    public void DepositWood() { Deposit(ResourceNode.ResourceType.Wood); }
    public void DepositStone() { Deposit(ResourceNode.ResourceType.Stone); }
    public void DepositFiber() { Deposit(ResourceNode.ResourceType.Fiber); }
    public void DepositMetal() { Deposit(ResourceNode.ResourceType.Metal); }
    public void DepositHighQualityMetal() { Deposit(ResourceNode.ResourceType.HighQualityMetal); }

    public void WithdrawWood() { Withdraw(ResourceNode.ResourceType.Wood); }
    public void WithdrawStone() { Withdraw(ResourceNode.ResourceType.Stone); }
    public void WithdrawFiber() { Withdraw(ResourceNode.ResourceType.Fiber); }
    public void WithdrawMetal() { Withdraw(ResourceNode.ResourceType.Metal); }
    public void WithdrawHighQualityMetal() { Withdraw(ResourceNode.ResourceType.HighQualityMetal); }

    public void DepositAllWood() { Deposit(ResourceNode.ResourceType.Wood, int.MaxValue); }
    public void WithdrawAllWood() { Withdraw(ResourceNode.ResourceType.Wood, int.MaxValue); }

    public void Refresh()
    {
        if (contentsText == null) return;
        if (chest == null)
        {
            contentsText.text = "Сундук не выбран";
            return;
        }

        contentsText.text =
            $"Сундук: {chest.StoredTotal}/{chest.Capacity}\n" +
            $"Дерево: {chest.GetAmount(ResourceNode.ResourceType.Wood)}\n" +
            $"Камень: {chest.GetAmount(ResourceNode.ResourceType.Stone)}\n" +
            $"Волокно: {chest.GetAmount(ResourceNode.ResourceType.Fiber)}\n" +
            $"Металл: {chest.GetAmount(ResourceNode.ResourceType.Metal)}\n" +
            $"Металл высокого качества: {chest.GetAmount(ResourceNode.ResourceType.HighQualityMetal)}";
    }

    private void Deposit(ResourceNode.ResourceType type) { Deposit(type, transferAmount); }
    private void Withdraw(ResourceNode.ResourceType type) { Withdraw(type, transferAmount); }

    private void Deposit(ResourceNode.ResourceType type, int amount)
    {
        if (chest == null) return;
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkObject chestObject = chest.GetComponent<NetworkObject>();
            NetworkObject playerObject = NetworkManager.Singleton.LocalClient != null
                ? NetworkManager.Singleton.LocalClient.PlayerObject : null;
            NetworkBuildingCommands commands = playerObject != null ? playerObject.GetComponent<NetworkBuildingCommands>() : null;
            if (chestObject != null && commands != null) commands.RequestChestTransfer(chestObject, (int)type, Mathf.Clamp(amount, 1, 10000), true);
            return;
        }
        if (playerInventory == null) return;
        chest.Deposit(playerInventory, type, amount);
        Refresh();
    }

    private void Withdraw(ResourceNode.ResourceType type, int amount)
    {
        if (chest == null) return;
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkObject chestObject = chest.GetComponent<NetworkObject>();
            NetworkObject playerObject = NetworkManager.Singleton.LocalClient != null
                ? NetworkManager.Singleton.LocalClient.PlayerObject : null;
            NetworkBuildingCommands commands = playerObject != null ? playerObject.GetComponent<NetworkBuildingCommands>() : null;
            if (chestObject != null && commands != null) commands.RequestChestTransfer(chestObject, (int)type, Mathf.Clamp(amount, 1, 10000), false);
            return;
        }
        if (playerInventory == null) return;
        chest.Withdraw(playerInventory, type, amount);
        Refresh();
    }
}
