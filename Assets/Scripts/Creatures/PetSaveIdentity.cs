using System;
using UnityEngine;

/// <summary>Стабильная локальная идентичность прирученного существа.</summary>
[DisallowMultipleComponent]
public class PetSaveIdentity : MonoBehaviour
{
    [SerializeField] private string prefabKey;
    [SerializeField] private string persistentId;
    [SerializeField] private Transform owner;
    public string PrefabKey => prefabKey;
    public string PersistentId => persistentId;
    public Transform Owner => owner;
    public bool IsTamed
    {
        get
        {
            DinosaurTaming land = GetComponent<DinosaurTaming>();
            UnderwaterCreatureTaming water = GetComponent<UnderwaterCreatureTaming>();
            PetCompanionController companion = GetComponent<PetCompanionController>();
            return (land != null && land.IsTamed) || (water != null && water.IsTamed) ||
                   (companion != null && companion.IsTamed);
        }
    }
    private void Awake() { EnsureId(); }
    public void Configure(string key) { Configure(key, null); }
    public void Configure(string key, string id)
    {
        prefabKey = string.IsNullOrWhiteSpace(key) ? string.Empty : key.Trim();
        persistentId = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id;
    }
    public void EnsureId()
    {
        if (string.IsNullOrWhiteSpace(persistentId)) persistentId = Guid.NewGuid().ToString("N");
    }
    public bool BindOwner(Transform newOwner)
    {
        if (newOwner == null || !IsTamed) return false;
        owner = newOwner;
        DinosaurTaming land = GetComponent<DinosaurTaming>();
        if (land != null) land.RestoreTamedOwner(newOwner);
        UnderwaterCreatureTaming water = GetComponent<UnderwaterCreatureTaming>();
        if (water != null) water.Claim(newOwner);
        PetCompanionController companion = GetComponent<PetCompanionController>();
        if (companion != null && companion.IsTamed) companion.Claim(newOwner);
        return true;
    }
    public void RestoreCommand(int command)
    {
        PetCompanionController companion = GetComponent<PetCompanionController>();
        if (companion != null)
        {
            int max = Enum.GetValues(typeof(PetCompanionController.Command)).Length - 1;
            companion.RestoreSavedCommand((PetCompanionController.Command)Mathf.Clamp(command, 0, max));
            return;
        }
        UnderwaterCreatureController underwater = GetComponent<UnderwaterCreatureController>();
        if (underwater != null)
            underwater.SetPetCommand((UnderwaterCreatureController.PetCommand)Mathf.Clamp(command, 0, 2));
    }
    public int ReadCommand()
    {
        PetCompanionController companion = GetComponent<PetCompanionController>();
        if (companion != null) return (int)companion.CurrentCommand;
        UnderwaterCreatureController underwater = GetComponent<UnderwaterCreatureController>();
        if (underwater != null) return (int)underwater.CurrentCommand;
        return 0;
    }
    public string ReadPetName()
    {
        PetCompanionController companion = GetComponent<PetCompanionController>();
        return companion != null ? companion.PetName : gameObject.name;
    }
    public void RestorePetName(string savedName)
    {
        PetCompanionController companion = GetComponent<PetCompanionController>();
        if (companion != null && !string.IsNullOrWhiteSpace(savedName)) companion.SetPetName(savedName);
    }
    public void RestoreTamedState()
    {
        DinosaurTaming land = GetComponent<DinosaurTaming>();
        if (land != null) land.SetTamedForLoad();
        UnderwaterCreatureTaming water = GetComponent<UnderwaterCreatureTaming>();
        if (water != null) water.SetTamedForLoad();
        PetCompanionController companion = GetComponent<PetCompanionController>();
        if (companion != null) companion.SetTamed(true);
    }
}