using System;
using UnityEngine;

/// <summary>Стабильный идентификатор и ключ prefab для локального сохранения построек.</summary>
[DisallowMultipleComponent]
public class BuildingSaveIdentity : MonoBehaviour
{
    [SerializeField] private string prefabKey;
    [SerializeField] private string persistentId;

    public string PrefabKey => prefabKey;
    public string PersistentId => persistentId;

    private void Awake()
    {
        EnsureId();
    }

    public void Configure(string key, string id)
    {
        prefabKey = string.IsNullOrWhiteSpace(key) ? string.Empty : key.Trim();
        persistentId = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id;
    }

    public void EnsureId()
    {
        if (string.IsNullOrWhiteSpace(persistentId))
            persistentId = Guid.NewGuid().ToString("N");
    }
}
