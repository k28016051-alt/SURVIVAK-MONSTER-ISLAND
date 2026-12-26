using UnityEngine;

public class FlyingDragonMount : MonoBehaviour
{
    [Header("Полет и движение")]
    [SerializeField] private float forwardSpeed=9f;
    [SerializeField] private float turnSpeed=65f;
    [SerializeField] private float verticalSpeed=6f;
    [SerializeField] private float acceleration=5f;
    [SerializeField] private Transform riderSeat;
    [SerializeField] private bool canFly=true;
    [SerializeField] private CreatureProfile profile;

    private Transform rider;
    private float forwardInput;
    private float turnInput;
    private float verticalInput;
    private float currentSpeed;

    public bool IsMounted=>rider!=null;

    private void Awake()
    {
        if(profile!=null){canFly=profile.canFly;forwardSpeed=profile.flightSpeed;verticalSpeed=profile.flightVerticalSpeed;}
    }

    public bool Mount(Transform player)
    {
        if(player==null || rider!=null)return false;
        rider=player;
        ThirdPersonPlayer movement=player.GetComponent<ThirdPersonPlayer>();
        if(movement!=null)movement.enabled=false;
        CharacterController controller=player.GetComponent<CharacterController>();
        if(controller!=null)controller.enabled=false;
        player.SetParent(riderSeat!=null?riderSeat:transform);
        player.localPosition=Vector3.zero;
        player.localRotation=Quaternion.identity;
        return true;
    }

    public void Dismount()
    {
        if(rider==null)return;
        Transform oldRider=rider;
        rider=null;
        oldRider.SetParent(null);
        oldRider.position=transform.position+transform.right*1.5f+Vector3.up;
        CharacterController controller=oldRider.GetComponent<CharacterController>();
        if(controller!=null)controller.enabled=true;
        ThirdPersonPlayer movement=oldRider.GetComponent<ThirdPersonPlayer>();
        if(movement!=null)movement.enabled=true;
        ClearInput();
    }

    public void SetForward(float value){forwardInput=Mathf.Clamp(value,-1,1);}
    public void SetTurn(float value){turnInput=Mathf.Clamp(value,-1,1);}
    public void SetVertical(float value){verticalInput=canFly?Mathf.Clamp(value,-1,1):0;}
    public void ClearInput(){forwardInput=turnInput=verticalInput=0;}

    private void Update()
    {
        if(rider==null)return;
        currentSpeed=Mathf.MoveTowards(currentSpeed,forwardInput*forwardSpeed,acceleration*Time.deltaTime);
        transform.Rotate(Vector3.up,turnInput*turnSpeed*Time.deltaTime);
        transform.position+=transform.forward*currentSpeed*Time.deltaTime;
        if(canFly)transform.position+=Vector3.up*verticalInput*verticalSpeed*Time.deltaTime;
        if(riderSeat!=null){rider.position=riderSeat.position;rider.rotation=riderSeat.rotation;}
    }

    private void OnDisable(){if(rider!=null)Dismount();}
}