using System.Collections;
using Unity.Netcode;
using UnityEngine;
[RequireComponent(typeof(Rigidbody),typeof(Collider))]
public class RocketProjectile : MonoBehaviour
{
[SerializeField,Min(1f)] private float speed=32f;
[SerializeField,Min(.1f)] private float lifeTime=8f;
private CombatItemData weapon;
private GameObject owner;
private bool detonated;
public void Launch(CombatItemData data,GameObject shooter,Vector3 direction)
{
weapon=data;owner=shooter;
Rigidbody body=GetComponent<Rigidbody>();
body.useGravity=false;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
body.velocity=direction.normalized*speed;transform.forward=direction.normalized;
if (GetComponent<NetworkObject>() == null || !GetComponent<NetworkObject>().IsSpawned) Destroy(gameObject,lifeTime);
else if (GetComponent<NetworkObject>().NetworkManager != null && GetComponent<NetworkObject>().NetworkManager.IsServer) StartCoroutine(ExpireAfterLifetime());
}
private IEnumerator ExpireAfterLifetime()
{
yield return new WaitForSeconds(lifeTime);
NetworkObject networkObject = GetComponent<NetworkObject>();
if (networkObject != null && networkObject.IsSpawned && networkObject.NetworkManager != null && networkObject.NetworkManager.IsServer) networkObject.Despawn(true);
}

private void OnCollisionEnter(Collision collision)
{
NetworkObject networkObject = GetComponent<NetworkObject>();
if (networkObject != null && networkObject.IsSpawned && (networkObject.NetworkManager == null || !networkObject.NetworkManager.IsServer)) return;
if(detonated || (owner!=null && collision.transform.root==owner.transform.root))return;
Vector3 point=collision.contactCount>0?collision.GetContact(0).point:transform.position;
Detonate(point);
}
private void Detonate(Vector3 point)
{
if(detonated)return;detonated=true;
if(weapon!=null)
{
float radius=Mathf.Max(1f,weapon.ExplosionRadius);
foreach(Collider hit in Physics.OverlapSphere(point,radius))
{
if(owner!=null && hit.transform.root==owner.transform.root)continue;
float distance=Vector3.Distance(point,hit.ClosestPoint(point));
float damage=weapon.Damage*Mathf.Clamp01(1f-distance/radius);
if(damage<=0f)continue;
CreatureAI creature=hit.GetComponentInParent<CreatureAI>();
if(creature!=null){creature.TakeDamage(damage);continue;}
PvPPlayerIdentity victimIdentity = hit.GetComponentInParent<PvPPlayerIdentity>();
PvPPlayerIdentity ownerIdentity = owner != null ? owner.GetComponent<PvPPlayerIdentity>() : null;
if (victimIdentity != null && (ownerIdentity == null || !ownerIdentity.CanDamage(victimIdentity))) continue;
Health health=hit.GetComponentInParent<Health>();
if(health!=null)
{
health.TakeDamage(damage, owner);
NetworkPlayerAuthority targetAuthority = health.GetComponent<NetworkPlayerAuthority>();
if(targetAuthority!=null) targetAuthority.ServerSetHealth(health.CurrentHealth);
continue;
}
CombatStructureHealth structure=hit.GetComponentInParent<CombatStructureHealth>();
if(structure!=null)structure.TakeDamage(damage,weapon);
}
}
NetworkObject networkObject = GetComponent<NetworkObject>();
if (networkObject != null && networkObject.IsSpawned)
{
    if (networkObject.NetworkManager != null && networkObject.NetworkManager.IsServer) networkObject.Despawn(true);
}
else Destroy(gameObject);
}
}