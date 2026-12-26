using System.Collections;
using UnityEngine;

public class WeaponVisualFeedback : MonoBehaviour
{
    [Header("Оружие и анимация")]
    [SerializeField] private Transform weaponTransform;
    [SerializeField] private Animator weaponAnimator;
    [SerializeField] private string fireTrigger = "Fire";
    [SerializeField] private string reloadTrigger = "Reload";
    [SerializeField] private ParticleSystem muzzleFlash;
    [SerializeField] private Light muzzleLight;
    [SerializeField, Min(0.01f)] private float lightFlashTime = .06f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip fireSound;
    [SerializeField] private AudioClip reloadSound;
    [SerializeField] private AudioClip impactSound;
    [SerializeField] private GameObject impactEffectPrefab;
    [SerializeField, Min(.1f)] private float impactEffectLifetime = 2f;

    [Header("Отдача")]
    [SerializeField] private Vector3 recoilPosition = new Vector3(0f, 0f, -.08f);
    [SerializeField] private Vector3 recoilRotation = new Vector3(-5f, 0f, 0f);
    [SerializeField, Min(.01f)] private float recoilReturnSpeed = 14f;

    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private Coroutine recoilRoutine;
    private Coroutine lightRoutine;

    private void Awake()
    {
        if (weaponTransform == null) weaponTransform = transform;
        initialPosition = weaponTransform.localPosition;
        initialRotation = weaponTransform.localRotation;
        if (muzzleLight != null) muzzleLight.enabled = false;
    }

    public void PlayShot()
    {
        if (weaponAnimator != null && !string.IsNullOrEmpty(fireTrigger))
            weaponAnimator.SetTrigger(fireTrigger);
        if (muzzleFlash != null) muzzleFlash.Play();

        if (muzzleLight != null)
        {
            if (lightRoutine != null) StopCoroutine(lightRoutine);
            lightRoutine = StartCoroutine(FlashLight());
        }

        PlaySound(fireSound);
        if (weaponTransform != null)
        {
            if (recoilRoutine != null) StopCoroutine(recoilRoutine);
            recoilRoutine = StartCoroutine(Recoil());
        }
    }

    public void PlayReload()
    {
        if (weaponAnimator != null && !string.IsNullOrEmpty(reloadTrigger))
            weaponAnimator.SetTrigger(reloadTrigger);
        PlaySound(reloadSound);
    }

    public void PlayImpact(Vector3 point)
    {
        PlaySound(impactSound);
        if (impactEffectPrefab == null) return;

        GameObject effect = Instantiate(
            impactEffectPrefab, point, Quaternion.LookRotation(Vector3.up));
        Destroy(effect, impactEffectLifetime);
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    private IEnumerator FlashLight()
    {
        muzzleLight.enabled = true;
        yield return new WaitForSeconds(lightFlashTime);
        if (muzzleLight != null) muzzleLight.enabled = false;
        lightRoutine = null;
    }

    private IEnumerator Recoil()
    {
        weaponTransform.localPosition = initialPosition + recoilPosition;
        weaponTransform.localRotation = initialRotation * Quaternion.Euler(recoilRotation);

        while (Vector3.Distance(weaponTransform.localPosition, initialPosition) > .001f ||
               Quaternion.Angle(weaponTransform.localRotation, initialRotation) > .1f)
        {
            weaponTransform.localPosition = Vector3.Lerp(
                weaponTransform.localPosition, initialPosition,
                Time.deltaTime * recoilReturnSpeed);
            weaponTransform.localRotation = Quaternion.Slerp(
                weaponTransform.localRotation, initialRotation,
                Time.deltaTime * recoilReturnSpeed);
            yield return null;
        }

        weaponTransform.localPosition = initialPosition;
        weaponTransform.localRotation = initialRotation;
        recoilRoutine = null;
    }
}