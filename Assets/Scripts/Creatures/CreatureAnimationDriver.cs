using System.Collections;
using UnityEngine;

// Связывает перемещение существа с Animator и даёт проиграться анимации смерти.
[RequireComponent(typeof(Animator))]
public class CreatureAnimationDriver : MonoBehaviour
{
[SerializeField] private Animator animator;
[SerializeField] private string speedParameter="Speed";
[SerializeField] private string groundedParameter="Grounded";
[SerializeField] private float speedDampTime=.12f;
[SerializeField] private float deathDisableDelay=3f;
private Vector3 previousPosition;
private bool dying;
private void Awake(){if(animator==null)animator=GetComponent<Animator>();previousPosition=transform.position;}
private void Update()
{
if(animator==null || dying)return;
Vector3 delta=transform.position-previousPosition;delta.y=0f;
float speed=delta.magnitude/Mathf.Max(Time.deltaTime,.0001f);previousPosition=transform.position;
if(!string.IsNullOrEmpty(speedParameter))animator.SetFloat(speedParameter,speed,speedDampTime,Time.deltaTime);
if(!string.IsNullOrEmpty(groundedParameter))animator.SetBool(groundedParameter,Physics.Raycast(transform.position+Vector3.up*.2f,Vector3.down,.5f));
}
public void TriggerAttack(string parameter="Attack"){if(animator!=null && !string.IsNullOrEmpty(parameter))animator.SetTrigger(parameter);}
public void TriggerDeath(string parameter="Death")
{
if(dying)return;dying=true;
if(animator!=null && !string.IsNullOrEmpty(parameter))animator.SetTrigger(parameter);
StartCoroutine(DisableAfterDeath());
}
private IEnumerator DisableAfterDeath(){yield return new WaitForSeconds(Mathf.Max(.1f,deathDisableDelay));gameObject.SetActive(false);}
}