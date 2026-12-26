using System;
using UnityEngine;

public class DinosaurBreeding : MonoBehaviour
{
    public enum Gender { Male, Female }

    [Header("Пара и размножение")]
    [SerializeField] private Gender gender;
    [SerializeField] private bool chooseGenderRandomly=true;
    [SerializeField] private bool isTamed;
    [SerializeField] private float partnerRange=5f;
    [SerializeField] private float breedingCooldown=600f;
    [SerializeField] private GameObject eggPrefab;
    [SerializeField] private Transform eggSpawnPoint;
    [SerializeField] private string speciesId="raptor";
    [SerializeField] private BabyCreatureGrowth growth;

    private float nextBreedTime;
    private DinosaurBreeding partner;

    public Gender Sex=>gender;
    public string SpeciesId=>speciesId;
    public bool CanBreed=>isTamed && Time.time>=nextBreedTime && (growth==null || growth.IsAdult);

    private void Awake()
    {
        if(chooseGenderRandomly)gender=Random.value<.5f?Gender.Male:Gender.Female;
        if(growth==null)growth=GetComponent<BabyCreatureGrowth>();
        DinosaurTaming taming=GetComponent<DinosaurTaming>();
        if(taming!=null)isTamed=taming.IsTamed;
    }

    public void SetTamed(bool value){isTamed=value;}

    public bool TryBreed()
    {
        if(!CanBreed || eggPrefab==null)return false;
        DinosaurBreeding mate=FindMate();
        if(mate==null || !mate.CanBreed || mate.gender==gender || mate.speciesId!=speciesId)return false;

        Transform point=eggSpawnPoint!=null?eggSpawnPoint:transform;
        GameObject eggObject=Instantiate(eggPrefab,point.position+transform.forward*1.2f,Quaternion.identity);
        CreatureEgg egg=eggObject.GetComponent<CreatureEgg>();
        if(egg==null)
        {
            Debug.LogWarning("SURVIVAK: на префаб яйца нужно добавить CreatureEgg.");
            Destroy(eggObject);
            return false;
        }

        CreatureGenetics a=GetComponent<CreatureGenetics>();
        CreatureGenetics b=mate.GetComponent<CreatureGenetics>();
        egg.SetParents(a,b);
        nextBreedTime=Time.time+breedingCooldown;
        mate.nextBreedTime=Time.time+mate.breedingCooldown;
        Debug.Log("SURVIVAK: пара "+speciesId+" отложила яйцо.");
        return true;
    }

    private DinosaurBreeding FindMate()
    {
        DinosaurBreeding[] candidates=FindObjectsOfType<DinosaurBreeding>();
        DinosaurBreeding best=null;
        float bestDistance=partnerRange;
        foreach(DinosaurBreeding candidate in candidates)
        {
            if(candidate==this || !candidate.CanBreed || candidate.gender==gender || candidate.speciesId!=speciesId)continue;
            float distance=Vector3.Distance(transform.position,candidate.transform.position);
            if(distance<=bestDistance){bestDistance=distance;best=candidate;}
        }
        return best;
    }

    [Serializable] private class BreedingSaveData { public Gender gender; public float cooldownRemaining; }

    public string SaveToJson()
    {
        return JsonUtility.ToJson(new BreedingSaveData {
            gender = gender,
            cooldownRemaining = Mathf.Max(0f, nextBreedTime - Time.time)
        });
    }

    public void LoadFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            BreedingSaveData data = JsonUtility.FromJson<BreedingSaveData>(json);
            if (data == null) return;
            gender = data.gender;
            nextBreedTime = Time.time + Mathf.Clamp(data.cooldownRemaining, 0f, 86400f * 30f);
        }
        catch (Exception e) { Debug.LogWarning("SURVIVAK: ошибка загрузки размножения: " + e.Message); }
    }
}
