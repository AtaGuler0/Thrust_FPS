using UnityEngine;

public class Gun : MonoBehaviour
{
    [Header("Models (FP / TP)")]
    public GameObject fpModel;
    public GameObject tpModel;

    [Header("Shooting")]
    public GameObject muzzleFlash;
    public float timeBetweenShots = .1f;
    public float heatPerShot = 1f;
    public bool isAutomatic;
    public int shotDamage;

    [Header("Recoil Pattern (Per Shot)")]
    
    public Vector2[] recoilPattern;
    public bool loopPattern = true;
    public float recoilReturnSpeed = 18f;
    public float recoilSnapiness = 25f;

    [Header("Zoom (ADS)")]
    public bool canZoom = false;
    public float zoomFOV = 40f;
    public float zoomSpeed = 12f;
    public float zoomSensitivityMultiplier = 0.7f;

    [Header("Weapon Sway/Bob")]
    public Transform weaponPivot;
    public float swayAmount = 1.5f;
    public float swaySmooth = 10f;
    public float bobFrequency = 8f;
    public float bobAmplitude = 0.02f;
    public float bobRotation = 1.2f;

    [Header("Fire Kick/Shake")]
    public float kickBack = 0.06f;
    public float kickUpRot = 2.0f;
    public float fireShakeRot = 0.6f;
    public float fireShakePos = 0.01f;
    public float fireShakeReturn = 18f;

    [Header("Weapon Draw")]
    [Tooltip("The firing lock is activated during the draw process.")]
    public float drawTime = 0.35f;

    [Header("Sound")]
    public AudioSource shotSound;
}