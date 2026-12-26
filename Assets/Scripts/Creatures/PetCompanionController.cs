using UnityEngine;

public class PetCompanionController : MonoBehaviour
{
    public enum Command { Follow, Stay, Defend }

    [Header("Питомец")]
    [SerializeField] private string petName="Питомец";
    [SerializeField] private bool isTamed;
    [SerializeField] private Transform owner;
    [SerializeField] private Command currentCommand=Command.Follow;
    [SerializeField] private CreatureAI creatureAI;
    [SerializeField] private PetProgression progression;

    public string PetName=>petName;
    public Command CurrentCommand=>currentCommand;
    public bool IsTamed=>isTamed;

    private void Awake()
    {
        if(creatureAI==null)creatureAI=GetComponent<CreatureAI>();
        if(progression==null)progression=GetComponent<PetProgression>();
    }

    public void SetTamed(bool value){isTamed=value;}

    public bool Claim(Transform player)
    {
        if(!isTamed || player==null)return false;
        owner=player;
        if(creatureAI!=null)creatureAI.enabled=true;
        SetCommand(Command.Follow);
        return true;
    }

    public bool SetPetName(string newName)
    {
        if(!isTamed || string.IsNullOrWhiteSpace(newName))return false;
        petName=newName.Trim();
        return true;
    }

    public bool SetCommand(Command command)
    {
        if(!isTamed || owner==null)return false;
        currentCommand=command;
        if(creatureAI!=null)creatureAI.ConfigureCompanion(owner,command);
        return true;
    }

    public bool AddExperience(float amount)
    {
        return isTamed && progression!=null && progression.AddExperience(amount);
    }

    public bool UpgradeHealth(){return isTamed && progression!=null && progression.UpgradeHealth();}
    public bool UpgradeDamage(){return isTamed && progression!=null && progression.UpgradeDamage();}
    public bool UpgradeSpeed(){return isTamed && progression!=null && progression.UpgradeSpeed();}
}