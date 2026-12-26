using System;
using UnityEngine;

public class PetProgression : MonoBehaviour
{
    [Header("Опыт и уровни")]
    [SerializeField,Min(1)] private int level=1;
    [SerializeField,Min(0)] private float experience;
    [SerializeField,Min(1)] private float firstLevelExperience=100f;
    [SerializeField,Min(1)] private float experienceGrowth=1.35f;
    [SerializeField,Min(0)] private int upgradePoints;

    [Header("Бонус за уровень")]
    [SerializeField] private float healthPerLevel=15f;
    [SerializeField] private float damagePerLevel=2f;
    [SerializeField] private float speedPerLevel=.15f;
    [SerializeField] private CreatureAI creatureAI;

    public int Level=>level;
    public float Experience=>experience;
    public float ExperienceToNext=>firstLevelExperience*Mathf.Pow(experienceGrowth,Mathf.Max(0,level-1));
    public int UpgradePoints=>upgradePoints;

    private void Awake(){if(creatureAI==null)creatureAI=GetComponent<CreatureAI>();}

    public bool AddExperience(float amount)
    {
        if(amount<=0)return false;
        experience+=amount;
        while(experience>=ExperienceToNext)
        {
            experience-=ExperienceToNext;
            level++;
            upgradePoints+=2;
            if(creatureAI!=null)creatureAI.ApplyProgressionBonuses(healthPerLevel,damagePerLevel,speedPerLevel);
            Debug.Log("SURVIVAK: питомец достиг уровня "+level);
        }
        return true;
    }

    public bool UpgradeHealth()
    {
        if(upgradePoints<=0 || creatureAI==null)return false;
        upgradePoints--;
        creatureAI.ApplyProgressionBonuses(20f,0,0);
        return true;
    }

    public bool UpgradeDamage()
    {
        if(upgradePoints<=0 || creatureAI==null)return false;
        upgradePoints--;
        creatureAI.ApplyProgressionBonuses(0,3f,0);
        return true;
    }

    public bool UpgradeSpeed()
    {
        if(upgradePoints<=0 || creatureAI==null)return false;
        upgradePoints--;
        creatureAI.ApplyProgressionBonuses(0,0,.2f);
        return true;
    }

    [Serializable] private class ProgressionSaveData { public int level; public float experience; public int upgradePoints; }

    public string SaveToJson()
    {
        return JsonUtility.ToJson(new ProgressionSaveData { level = level, experience = experience, upgradePoints = upgradePoints });
    }

    public void LoadFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            ProgressionSaveData data = JsonUtility.FromJson<ProgressionSaveData>(json);
            if (data == null) return;
            level = Mathf.Max(1, data.level);
            experience = Mathf.Max(0f, data.experience);
            upgradePoints = Mathf.Max(0, data.upgradePoints);
        }
        catch (Exception e) { Debug.LogWarning("SURVIVAK: ошибка загрузки прокачки питомца: " + e.Message); }
    }
}
