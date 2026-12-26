using System;
using UnityEngine;

public class CreatureGenetics : MonoBehaviour
{
    public enum GeneRarity { Common, Uncommon, Rare, Epic, Legendary }
    public enum Element { None, Fire, Ice, Storm, Shadow }

    [Header("Наследственность")]
    [SerializeField] private GeneRarity rarity;
    [SerializeField] private Element element;
    [SerializeField] private Color bodyColor=Color.white;
    [SerializeField,Range(.8f,1.2f)] private float healthMultiplier=1f;
    [SerializeField,Range(.8f,1.2f)] private float damageMultiplier=1f;
    [SerializeField,Range(.8f,1.2f)] private float speedMultiplier=1f;
    [SerializeField] private Renderer[] bodyRenderers;

    public GeneRarity Rarity=>rarity;
    public Element CreatureElement=>element;
    public float HealthMultiplier=>healthMultiplier;
    public float DamageMultiplier=>damageMultiplier;
    public float SpeedMultiplier=>speedMultiplier;
    public Color BodyColor=>bodyColor;

    private void Awake()
    {
        if(bodyRenderers==null || bodyRenderers.Length==0)
            bodyRenderers=GetComponentsInChildren<Renderer>();
    }

    public void RollRandomGenes()
    {
        float roll=Random.value;
        rarity=roll<.01f?GeneRarity.Legendary:
               roll<.05f?GeneRarity.Epic:
               roll<.18f?GeneRarity.Rare:
               roll<.42f?GeneRarity.Uncommon:GeneRarity.Common;

        float bonus=rarity==GeneRarity.Legendary?.20f:
                    rarity==GeneRarity.Epic?.14f:
                    rarity==GeneRarity.Rare?.09f:
                    rarity==GeneRarity.Uncommon?.04f:0f;
        healthMultiplier=Random.Range(1f-bonus*.35f,1f+bonus);
        damageMultiplier=Random.Range(1f-bonus*.35f,1f+bonus);
        speedMultiplier=Random.Range(1f-bonus*.35f,1f+bonus);

        Element[] elements={Element.None,Element.Fire,Element.Ice,Element.Storm,Element.Shadow};
        element=(int)rarity>=(int)GeneRarity.Rare?elements[Random.Range(0,elements.Length)]:Element.None;
        bodyColor=PickColor(element,rarity);
        ApplyAppearance();
    }


    public void InheritFrom(CreatureGenetics first,CreatureGenetics second)
    {
        if(first==null || second==null){RollRandomGenes();return;}
        // Редкость ребёнка обычно близка к худшей из двух родительских.
        int inherited=Mathf.Min((int)first.rarity,(int)second.rarity);
        int bonusRoll=Random.Range(0,100);
        if(bonusRoll<10 && inherited<4)inherited++;
        rarity=(GeneRarity)inherited;

        // Каждый родитель передаёт один из своих признаков.
        CreatureGenetics chosen=Random.value<.5f?first:second;
        element=chosen.element;
        healthMultiplier=Mathf.Clamp((first.healthMultiplier+second.healthMultiplier)*.5f+Random.Range(-.035f,.035f),.8f,1.2f);
        damageMultiplier=Mathf.Clamp((first.damageMultiplier+second.damageMultiplier)*.5f+Random.Range(-.035f,.035f),.8f,1.2f);
        speedMultiplier=Mathf.Clamp((first.speedMultiplier+second.speedMultiplier)*.5f+Random.Range(-.035f,.035f),.8f,1.2f);
        bodyColor=PickColor(element,rarity);
        ApplyAppearance();
    }

    private Color PickColor(Element type,GeneRarity geneRarity)
    {
        switch(type)
        {
            case Element.Fire:return new Color(1f,.42f,.18f);
            case Element.Ice:return new Color(.48f,.85f,1f);
            case Element.Storm:return new Color(.75f,.68f,1f);
            case Element.Shadow:return new Color(.38f,.28f,.48f);
            default:
                if(geneRarity==GeneRarity.Legendary)return new Color(1f,.78f,.25f);
                if(geneRarity==GeneRarity.Epic)return new Color(.85f,.48f,1f);
                if(geneRarity==GeneRarity.Rare)return new Color(.4f,1f,.65f);
                if(geneRarity==GeneRarity.Uncommon)return new Color(.7f,.85f,.55f);
                return Color.white;
        }
    }

    public void ApplyAppearance()
    {
        if(bodyRenderers==null)return;
        foreach(Renderer body in bodyRenderers)
        {
            if(body==null)continue;
            foreach(Material material in body.materials)
                if(material.HasProperty("_Color"))material.color=bodyColor;
        }
    }

    public string GetDisplayName()
    {
        string prefix=rarity==GeneRarity.Legendary?"Легендарный":
            rarity==GeneRarity.Epic?"Эпический":
            rarity==GeneRarity.Rare?"Редкий":
            rarity==GeneRarity.Uncommon?"Необычный":"Обычный";
        string suffix=element==Element.None?"": " ("+element+")";
        return prefix+suffix;
    }

    [Serializable] private class GeneticsSaveData
    {
        public GeneRarity rarity; public Element element; public Color bodyColor;
        public float healthMultiplier; public float damageMultiplier; public float speedMultiplier;
    }

    public string SaveToJson()
    {
        return JsonUtility.ToJson(new GeneticsSaveData {
            rarity = rarity, element = element, bodyColor = bodyColor,
            healthMultiplier = healthMultiplier, damageMultiplier = damageMultiplier, speedMultiplier = speedMultiplier
        });
    }

    public void LoadFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            GeneticsSaveData data = JsonUtility.FromJson<GeneticsSaveData>(json);
            if (data == null) return;
            rarity = data.rarity; element = data.element; bodyColor = data.bodyColor;
            healthMultiplier = Mathf.Clamp(data.healthMultiplier, .8f, 1.2f);
            damageMultiplier = Mathf.Clamp(data.damageMultiplier, .8f, 1.2f);
            speedMultiplier = Mathf.Clamp(data.speedMultiplier, .8f, 1.2f);
            ApplyAppearance();
        }
        catch (Exception e) { Debug.LogWarning("SURVIVAK: ошибка загрузки генетики: " + e.Message); }
    }
}
