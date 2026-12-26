using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;

/// <summary>Простая панель ресурсов шкафа территории. Назначь методы кнопкам UI.</summary>
public class TerritoryCupboardPanel : MonoBehaviour
{
    [SerializeField] private TerritoryCupboard cupboard;
    [SerializeField] private Inventory playerInventory;
    [SerializeField] private string playerId = "local_player";
    [SerializeField] private Text statusText;
    [SerializeField, Min(1)] private int transferAmount = 100;

    public void SetCupboard(TerritoryCupboard target) { cupboard = target; Refresh(); }
    public void DepositWood() { TransferDeposit(0); }
    public void DepositStone() { TransferDeposit(1); }
    public void DepositMetal() { TransferDeposit(2); }
    public void WithdrawWood() { TransferWithdraw(0); }
    public void WithdrawStone() { TransferWithdraw(1); }
    public void WithdrawMetal() { TransferWithdraw(2); }

    public void Refresh()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening &&
            NetworkManager.Singleton.LocalClient != null && NetworkManager.Singleton.LocalClient.PlayerObject != null)
        {
            PvPPlayerIdentity identity = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<PvPPlayerIdentity>();
            if (identity != null) playerId = identity.PlayerId;
        }
        if (statusText == null) return;
        if (cupboard == null) { statusText.text = "Шкаф не выбран"; return; }
        bool online = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        if (!online && !cupboard.CanAccess(playerId)) { statusText.text = "Нет доступа к шкафу"; return; }
        statusText.text = "ШКАФ ТЕРРИТОРИИ" + (online ? " (сервер проверит доступ)" : "") + "\n" +
            $"Дерево: {cupboard.StoredWood}\nКамень: {cupboard.StoredStone}\nМеталл: {cupboard.StoredMetal}\n" +
            $"Радиус защиты: {cupboard.ProtectionRadius:0} м\n" +
            $"Содержание: {(cupboard.UpkeepActive ? "оплачено" : "не хватает ресурсов")}";
    }

    private void TransferDeposit(int type)
    {
        if (cupboard == null) return;
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkObject target = cupboard.GetComponent<NetworkObject>();
            NetworkObject player = NetworkManager.Singleton.LocalClient != null ? NetworkManager.Singleton.LocalClient.PlayerObject : null;
            NetworkBuildingCommands commands = player != null ? player.GetComponent<NetworkBuildingCommands>() : null;
            if (target != null && commands != null) commands.RequestCupboardTransfer(target, type, transferAmount, true);
            return;
        }
        if (!CanUse()) return;
        if (type == 0) cupboard.DepositWood(playerInventory, transferAmount);
        else if (type == 1) cupboard.DepositStone(playerInventory, transferAmount);
        else cupboard.DepositMetal(playerInventory, transferAmount);
        Refresh();
    }

    private void TransferWithdraw(int type)
    {
        if (cupboard == null) return;
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkObject target = cupboard.GetComponent<NetworkObject>();
            NetworkObject player = NetworkManager.Singleton.LocalClient != null ? NetworkManager.Singleton.LocalClient.PlayerObject : null;
            NetworkBuildingCommands commands = player != null ? player.GetComponent<NetworkBuildingCommands>() : null;
            if (target != null && commands != null) commands.RequestCupboardTransfer(target, type, transferAmount, false);
            return;
        }
        if (!CanUse()) return;
        if (type == 0) cupboard.WithdrawWood(playerInventory, transferAmount);
        else if (type == 1) cupboard.WithdrawStone(playerInventory, transferAmount);
        else cupboard.WithdrawMetal(playerInventory, transferAmount);
        Refresh();
    }

    private bool CanUse()
    {
        if (cupboard == null || playerInventory == null || !cupboard.CanAccess(playerId)) return false;
        return true;
    }
}
