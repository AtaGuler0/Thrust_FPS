using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class PlayerController : MonoBehaviourPunCallbacks
{
    [Header("Appearance")]
    public Material[] allSkins;
    public Renderer playerModel; 

    [Header("Look")]
    public Transform viewPoint;
    public float mouseSensitivity = 1f;
    public bool invertLook;
    private float verticalRotStore;
    private Vector2 mouseInput;

    [Header("Movement")]
    public float moveSpeed = 5f, runSpeed = 8f;
    private float activeMoveSpeed;
    private Vector3 moveDir;

    [Header("Jump & Gravity")]
    public float jumpForce = 12f, gravityMod = 2.5f;
    private float verticalVelocity;

    [Header("Ground Check")]
    public Transform groundCheckPoint;
    public LayerMask groundLayers;
    public float groundCheckDistance = .2f;
    public float groundCheckRadius = .2f;
    private bool isGrounded;

    [Header("References")]
    public CharacterController charCon;
    private Camera cam;

    [Header("VFX")]
    public GameObject bulletImpact;
    public GameObject playerHitImpact; 

    [Header("Health")] 
    public int maxHealth = 100;
    private int currentHealth;

    [Header("Overheat")]
    public float maxHeat = 10f, coolRate = 4f, overheatCoolRate = 5f;
    private float heatCounter;
    private bool overHeated;

    [Header("Guns")]
    public Gun[] allGuns;
    private int selectedGun;

    [Header("Weapon Switch Cooldown")]
    public float weaponSwitchCooldown = 0.25f;
    private float weaponSwitchCounter;

    [Header("Weapon Draw UI")]
    public bool showDrawSlider = true;
    private float weaponDrawCounter;
    private float weaponDrawDuration;

    [Header("Muzzle Flash")]
    public float muzzleDisplayTime = 0.05f;
    private float muzzleCounter;

    [Header("Recoil Tuning (Global)")]
    public float recoilPitchMultiplier = 1.5f;
    public float recoilYawMultiplier = 0.5f;

    private Vector2 recoilTarget;
    private Vector2 recoilCurrent;
    private int recoilPatternIndex;

    [Header("Camera Settings")]
    public float defaultFOV = 60f; 
    
    private float currentSensitivity;

    private Vector3 weaponDefaultLocalPos;
    private Quaternion weaponDefaultLocalRot;
    private float bobTimer;
    private Vector3 firePosImpulse;
    private Vector3 fireRotImpulse;

    private float shotCounter;

    [Header("Sprint FOV")]
    public float sprintFOV = 90f;
    public float fovLerpSpeed = 10f;
    public bool sprintFOVOnlyWhenMoving = true;

    [Header("Stamina")]
    public float maxStamina = 6f;
    public float staminaDrainPerSecond = 2.2f;
    public float staminaRegenPerSecond = 1.6f;
    public float staminaRegenDelay = 0.6f;

    private float staminaCounter;
    private float staminaRegenDelayCounter;
    private bool isSprinting;

    [Header("Headbob")]
    public bool enableHeadbob = true;
    public float walkBobFrequency = 10f;
    public float walkBobAmplitude = 0.03f;

    public float sprintBobFrequency = 13f;
    public float sprintBobAmplitude = 0.045f;

    [Tooltip("Havada iken çok az bob (0 = hiç)")]
    public float airBobMultiplier = 0.15f;

    [Tooltip("ADS iken bob çarpanı")]
    public float adsBobMultiplier = 0.35f;

    [Header("Jump/Land Headbob")]
    public float jumpLift = 0.03f;
    public float landDip = 0.06f;
    public float landReturnSpeed = 14f;

    [Header("Headbob Smoothing")]
    public float headbobSmooth = 12f;

    private Vector3 viewPointDefaultLocalPos;
    private float headbobTimer;
    private bool wasGrounded;
    private float landOffset;
    private float jumpOffset;

    [Header("Audio")]
    public AudioSource footstepSlow;
    public AudioSource footstepFast;

    void Start()
    {
        if (photonView.IsMine)
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>())
            {
                if (viewPoint != null && renderer.gameObject.transform.IsChildOf(viewPoint)) 
                    continue; 
                
                renderer.enabled = false;
            }
        }

        Cursor.lockState = CursorLockMode.Locked;

        if (charCon == null) charCon = GetComponent<CharacterController>();
        cam = Camera.main;

        currentSensitivity = mouseSensitivity;

        if (UIController.instance != null && UIController.instance.weaponTempSlider != null)
            UIController.instance.weaponTempSlider.maxValue = maxHeat;

        staminaCounter = maxStamina;
        if (UIController.instance != null && UIController.instance.staminaSlider != null)
        {
            UIController.instance.staminaSlider.maxValue = maxStamina;
            UIController.instance.staminaSlider.value = staminaCounter;
        }

        if (showDrawSlider && UIController.instance != null && UIController.instance.weaponDrawSlider != null)
            UIController.instance.weaponDrawSlider.gameObject.SetActive(false);

        if (viewPoint != null)
            viewPointDefaultLocalPos = viewPoint.localPosition;

        wasGrounded = false;
        landOffset = 0f;
        jumpOffset = 0f;

        if (allGuns != null && allGuns.Length > 0)
        {
            if (PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom)
            {
                photonView.RPC("SetGun", RpcTarget.All, selectedGun);
            }
            else
            {
                SwitchGun();
            }
        }

        currentHealth = maxHealth;
        
        if (UIController.instance != null && UIController.instance.healthSlider != null)
        {
            UIController.instance.healthSlider.maxValue = maxHealth;
            UIController.instance.healthSlider.value = currentHealth;
        }

        if (SpawnManager.instance != null)
        {
            Transform newTrans = SpawnManager.instance.GetSpawnPoint();
            if (newTrans != null)
            {
                if (charCon != null) charCon.enabled = false;

                transform.position = newTrans.position;
                transform.rotation = newTrans.rotation;

                if (charCon != null) charCon.enabled = true;
            }
        }

        if (allSkins.Length > 0 && playerModel != null)
        {
            if (PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom)
            {
                playerModel.material = allSkins[photonView.Owner.ActorNumber % allSkins.Length];
            }
            else
            {
                playerModel.material = allSkins[0]; 
            }
        }
    }

    void Update()
    {
        if(photonView.IsMine)
        {

        if (charCon == null) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
        }
        else if (Cursor.lockState == CursorLockMode.None)
        {
            if (Input.GetMouseButtonDown(0) && !UIController.instance.optionsScreen.activeInHierarchy)
            {
                Cursor.lockState = CursorLockMode.Locked;
            }
        }

        if (shotCounter > 0f) shotCounter -= Time.deltaTime;
        if (weaponSwitchCounter > 0f) weaponSwitchCounter -= Time.deltaTime;

        if (weaponDrawCounter > 0f)
        {
            weaponDrawCounter -= Time.deltaTime;
            if (weaponDrawCounter < 0f) weaponDrawCounter = 0f;
        }

        if (showDrawSlider && UIController.instance != null && UIController.instance.weaponDrawSlider != null)
        {
            bool shouldShow = weaponDrawCounter > 0f;

            if (UIController.instance.weaponDrawSlider.gameObject.activeSelf != shouldShow)
                UIController.instance.weaponDrawSlider.gameObject.SetActive(shouldShow);

            if (shouldShow)
                UIController.instance.weaponDrawSlider.value = weaponDrawDuration - weaponDrawCounter;
        }

        HandleZoom();

        mouseInput = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * currentSensitivity;

        if (groundCheckPoint != null)
        {
            RaycastHit hit;
            bool hitGround = Physics.SphereCast(
                groundCheckPoint.position,
                groundCheckRadius,
                Vector3.down,
                out hit,
                groundCheckDistance,
                groundLayers,
                QueryTriggerInteraction.Ignore
            );

            bool slopeOk = !hitGround || Vector3.Angle(hit.normal, Vector3.up) <= charCon.slopeLimit;
            isGrounded = (hitGround && slopeOk) || charCon.isGrounded;
        }
        else
        {
            isGrounded = charCon.isGrounded;
        }

        if (allGuns != null && allGuns.Length > 0)
        {
            Gun g = allGuns[selectedGun];
            recoilTarget = Vector2.Lerp(recoilTarget, Vector2.zero, g.recoilReturnSpeed * Time.deltaTime);
            recoilCurrent = Vector2.Lerp(recoilCurrent, recoilTarget, g.recoilSnapiness * Time.deltaTime);
        }
        else
        {
            recoilTarget = Vector2.zero;
            recoilCurrent = Vector2.zero;
        }

        float recoilYawThisFrame = recoilCurrent.y;
        transform.rotation = Quaternion.Euler(
            0f,
            transform.rotation.eulerAngles.y + mouseInput.x + recoilYawThisFrame,
            0f
        );

        verticalRotStore += mouseInput.y;
        verticalRotStore = Mathf.Clamp(verticalRotStore, -60f, 60f);

        float basePitch = invertLook ? verticalRotStore : -verticalRotStore;
        float finalPitch = basePitch - recoilCurrent.x;
        viewPoint.rotation = Quaternion.Euler(finalPitch, viewPoint.rotation.eulerAngles.y, viewPoint.rotation.eulerAngles.z);

        bool movingInput = (Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.01f || Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.01f);
        bool shift = Input.GetKey(KeyCode.LeftShift);

        Gun currentGun = (allGuns != null && allGuns.Length > 0) ? allGuns[selectedGun] : null;
        bool ads = currentGun != null && currentGun.canZoom && Input.GetMouseButton(1);

        isSprinting = shift
            && (!sprintFOVOnlyWhenMoving || movingInput)
            && movingInput
            && !ads
            && staminaCounter > 0.05f;

        if (isSprinting)
        {
            staminaCounter -= staminaDrainPerSecond * Time.deltaTime;
            staminaRegenDelayCounter = staminaRegenDelay;
        }
        else
        {
            if (staminaRegenDelayCounter > 0f)
                staminaRegenDelayCounter -= Time.deltaTime;
            else
                staminaCounter += staminaRegenPerSecond * Time.deltaTime;
        }

        staminaCounter = Mathf.Clamp(staminaCounter, 0f, maxStamina);

        if (UIController.instance != null && UIController.instance.staminaSlider != null)
            UIController.instance.staminaSlider.value = staminaCounter;

        HandleSprintFOV();

        activeMoveSpeed = isSprinting ? runSpeed : moveSpeed;

        moveDir = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        Vector3 movement = ((transform.forward * moveDir.z) + (transform.right * moveDir.x)).normalized * activeMoveSpeed;

        if (isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;

        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            verticalVelocity = jumpForce;

            if (enableHeadbob)
                jumpOffset = jumpLift;
        }

        verticalVelocity += Physics.gravity.y * Time.deltaTime * gravityMod;
        movement.y = verticalVelocity;

        charCon.Move(movement * Time.deltaTime);

        
        if (isGrounded && movingInput)
        {
            if (isSprinting) 
            {
                if (footstepFast != null && !footstepFast.isPlaying) footstepFast.Play();
                if (footstepSlow != null && footstepSlow.isPlaying) footstepSlow.Stop();
            }
            else
            {
                if (footstepSlow != null && !footstepSlow.isPlaying) footstepSlow.Play();
                if (footstepFast != null && footstepFast.isPlaying) footstepFast.Stop();
            }
        }
        else 
        {
            if (footstepFast != null && footstepFast.isPlaying) footstepFast.Stop();
            if (footstepSlow != null && footstepSlow.isPlaying) footstepSlow.Stop();
        }
        // ---------------------------------

        HandleHeadbob(ads);
        HandleWeaponSwayBob();

        if (allGuns != null && allGuns.Length > 0 && weaponSwitchCounter <= 0f)
        {
            float scroll = Input.GetAxisRaw("Mouse ScrollWheel");

            if (scroll > 0f)
            {
                int tempGun = selectedGun + 1;
                if (tempGun >= allGuns.Length) tempGun = 0;
                
                if (PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom)
                    photonView.RPC("SetGun", RpcTarget.All, tempGun);
                else
                    SwitchGun(tempGun); // Offline mod
                
                weaponSwitchCounter = weaponSwitchCooldown;
            }
            else if (scroll < 0f)
            {
                int tempGun = selectedGun - 1;
                if (tempGun < 0) tempGun = allGuns.Length - 1;
                
                if (PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom)
                    photonView.RPC("SetGun", RpcTarget.All, tempGun);
                else
                    SwitchGun(tempGun); // Offline mod 

                weaponSwitchCounter = weaponSwitchCooldown;
            }

            for (int i = 0; i < allGuns.Length; i++)
            {
                if (Input.GetKeyDown((i + 1).ToString()))
                {
                    if (selectedGun != i)
                    {
                        if (PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom)
                            photonView.RPC("SetGun", RpcTarget.All, i);
                        else
                            SwitchGun(i); // Offline mod 
                        
                        weaponSwitchCounter = weaponSwitchCooldown;
                    }
                }
            }
        }

        if (allGuns != null && allGuns.Length > 0 &&
            allGuns[selectedGun].muzzleFlash != null &&
            allGuns[selectedGun].muzzleFlash.activeInHierarchy)
        {
            muzzleCounter -= Time.deltaTime;
            if (muzzleCounter <= 0f)
                allGuns[selectedGun].muzzleFlash.SetActive(false);
        }

        if (!overHeated && allGuns != null && allGuns.Length > 0)
        {
            Gun g = allGuns[selectedGun];
            bool canShoot = weaponSwitchCounter <= 0f && weaponDrawCounter <= 0f;

            if (canShoot)
            {
                if (!g.isAutomatic)
                {
                    if (Input.GetMouseButtonDown(0) && shotCounter <= 0f)
                        Shoot();
                }
                else
                {
                    if (Input.GetMouseButton(0) && shotCounter <= 0f)
                        Shoot();
                }
            }

            heatCounter -= coolRate * Time.deltaTime;
        }
        else
        {
            heatCounter -= overheatCoolRate * Time.deltaTime;
            if (heatCounter <= 0)
            {
                overHeated = false;
                heatCounter = 0f;

                if (UIController.instance != null && UIController.instance.overheatedMessage != null)
                    UIController.instance.overheatedMessage.gameObject.SetActive(false);
            }
        }

        if (heatCounter < 0f) heatCounter = 0f;

        if (UIController.instance != null && UIController.instance.weaponTempSlider != null)
            UIController.instance.weaponTempSlider.value = heatCounter;
        }
    }

    void LateUpdate()
    {
        if (!photonView.IsMine) return;

        if (cam == null || viewPoint == null) return;

        if (MatchManager.instance != null && MatchManager.instance.state == MatchManager.GameState.Playing)
        {
            cam.transform.position = viewPoint.position;
            cam.transform.rotation = viewPoint.rotation;
        }
        else if (MatchManager.instance != null && MatchManager.instance.mapCamPoint != null)
        {
            cam.transform.position = MatchManager.instance.mapCamPoint.position;
            cam.transform.rotation = MatchManager.instance.mapCamPoint.rotation;
        }
    }

    [PunRPC]
    public void SetGun(int gunToSwitchTo)
    {
        if(gunToSwitchTo < allGuns.Length)
        {
            selectedGun = gunToSwitchTo;
            SwitchGun();
        }
    }

    // SwitchGun for offline Test
    public void SwitchGun(int gunToSwitchTo)
    {
        if(gunToSwitchTo < allGuns.Length)
        {
            selectedGun = gunToSwitchTo;
            SwitchGun();
        }
    }

    void SwitchGun()
    {
        if (allGuns == null || allGuns.Length == 0) return;

        foreach (Gun gun in allGuns)
        {
            if (gun == null) continue;

            gun.gameObject.SetActive(false);

            if (gun.fpModel != null) gun.fpModel.SetActive(false);
            if (gun.tpModel != null) gun.tpModel.SetActive(false);

            if (gun.muzzleFlash != null)
                gun.muzzleFlash.SetActive(false);
        }

        allGuns[selectedGun].gameObject.SetActive(true);

        Gun g = allGuns[selectedGun];

        if (photonView.IsMine)
        {
            if (g.fpModel != null) g.fpModel.SetActive(true);
            if (g.tpModel != null) g.tpModel.SetActive(false);
        }
        else
        {
            if (g.fpModel != null) g.fpModel.SetActive(false);
            if (g.tpModel != null) g.tpModel.SetActive(true);
        }

        if (g.muzzleFlash != null)
            g.muzzleFlash.SetActive(false);

        muzzleCounter = 0f;

        recoilTarget = Vector2.zero;
        recoilCurrent = Vector2.zero;
        recoilPatternIndex = 0;

        shotCounter = 0f;

        if (cam != null) cam.fieldOfView = defaultFOV;
        currentSensitivity = mouseSensitivity;

        if (g.weaponPivot != null)
        {
            weaponDefaultLocalPos = g.weaponPivot.localPosition;
            weaponDefaultLocalRot = g.weaponPivot.localRotation;
        }

        bobTimer = 0f;
        firePosImpulse = Vector3.zero;
        fireRotImpulse = Vector3.zero;

        weaponDrawDuration = Mathf.Max(0.01f, g.drawTime);
        weaponDrawCounter = weaponDrawDuration;

        if (showDrawSlider && UIController.instance != null && UIController.instance.weaponDrawSlider != null)
        {
            UIController.instance.weaponDrawSlider.maxValue = weaponDrawDuration;
            UIController.instance.weaponDrawSlider.value = 0f;
            UIController.instance.weaponDrawSlider.gameObject.SetActive(true);
        }
    }

    private void Shoot()
    {
        if (cam == null || allGuns == null || allGuns.Length == 0) return;

        Gun g = allGuns[selectedGun];
        if (g == null) return;

        Ray ray = cam.ViewportPointToRay(new Vector3(.5f, .5f, 0f));
        ray.origin = cam.transform.position;

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            if (hit.collider.gameObject.CompareTag("Player")) 
            {
                Debug.Log("Hit " + hit.collider.gameObject.GetPhotonView().Owner.NickName);
                if (PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom)
                {
                    PhotonNetwork.Instantiate(playerHitImpact.name, hit.point, Quaternion.identity);
                    hit.collider.gameObject.GetPhotonView().RPC("DealDamage", RpcTarget.All, photonView.Owner.NickName, allGuns[selectedGun].shotDamage, PhotonNetwork.LocalPlayer.ActorNumber);
                }
            }
            else
            {
                GameObject bulletImpactObject = Instantiate(bulletImpact, hit.point + (hit.normal * .002f), Quaternion.LookRotation(hit.normal, Vector3.up));
                Destroy(bulletImpactObject, 10f);
            }
        }

        if (g.muzzleFlash != null)
        {
            g.muzzleFlash.SetActive(true);
            muzzleCounter = muzzleDisplayTime;
        }

        if (g.shotSound != null) 
        {
            g.shotSound.Stop();
            g.shotSound.Play();
        }

        if (g.recoilPattern != null && g.recoilPattern.Length > 0)
        {
            int idx = Mathf.Clamp(recoilPatternIndex, 0, g.recoilPattern.Length - 1);
            Vector2 step = g.recoilPattern[idx];

            recoilTarget.x += step.x * recoilPitchMultiplier;
            recoilTarget.y += step.y * recoilYawMultiplier;

            recoilPatternIndex++;
            if (recoilPatternIndex >= g.recoilPattern.Length)
                recoilPatternIndex = g.loopPattern ? 0 : g.recoilPattern.Length - 1;
        }

        TriggerFireShake();

        shotCounter = g.timeBetweenShots;

        heatCounter += g.heatPerShot;
        if (heatCounter >= maxHeat)
        {
            heatCounter = maxHeat;
            overHeated = true;

            if (UIController.instance != null && UIController.instance.overheatedMessage != null)
                UIController.instance.overheatedMessage.gameObject.SetActive(true);
        }
    }

    private void HandleZoom()
    {
        if (cam == null || allGuns == null || allGuns.Length == 0) return;

        Gun g = allGuns[selectedGun];
        if (g == null) return;

        bool wantsZoom = g.canZoom && Input.GetMouseButton(1);

        float targetFOV = wantsZoom ? g.zoomFOV : defaultFOV;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, g.zoomSpeed * Time.deltaTime);

        float targetSensitivity = wantsZoom ? mouseSensitivity * g.zoomSensitivityMultiplier : mouseSensitivity;
        currentSensitivity = Mathf.Lerp(currentSensitivity, targetSensitivity, g.zoomSpeed * Time.deltaTime);
    }

    private void HandleSprintFOV()
    {
        if (cam == null) return;

        Gun g = (allGuns != null && allGuns.Length > 0) ? allGuns[selectedGun] : null;
        bool ads = g != null && g.canZoom && Input.GetMouseButton(1);
        if (ads) return;

        float target = isSprinting ? sprintFOV : defaultFOV;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, target, fovLerpSpeed * Time.deltaTime);
    }

    private void HandleHeadbob(bool ads)
    {
        if (!enableHeadbob || viewPoint == null) return;

        if (!wasGrounded && isGrounded)
            landOffset = -Mathf.Abs(landDip);

        wasGrounded = isGrounded;

        landOffset = Mathf.Lerp(landOffset, 0f, landReturnSpeed * Time.deltaTime);
        jumpOffset = Mathf.Lerp(jumpOffset, 0f, landReturnSpeed * Time.deltaTime);

        Vector3 horizVel = charCon.velocity;
        horizVel.y = 0f;
        float speed01 = Mathf.Clamp01(horizVel.magnitude / runSpeed);

        float freq = isSprinting ? sprintBobFrequency : walkBobFrequency;
        float amp = isSprinting ? sprintBobAmplitude : walkBobAmplitude;

        float mult = ads ? adsBobMultiplier : 1f;
        if (!isGrounded) mult *= airBobMultiplier;

        if (speed01 > 0.01f)
            headbobTimer += Time.deltaTime * freq * (0.5f + speed01);
        else
            headbobTimer = Mathf.Lerp(headbobTimer, 0f, 8f * Time.deltaTime);

        float sin = Mathf.Sin(headbobTimer);
        float cos = Mathf.Cos(headbobTimer * 2f);

        Vector3 bob = new Vector3(
            cos * amp * 0.5f,
            Mathf.Abs(sin) * amp,
            0f
        ) * speed01 * mult;

        Vector3 targetLocalPos = viewPointDefaultLocalPos + bob + new Vector3(0f, landOffset + jumpOffset, 0f);

        viewPoint.localPosition = Vector3.Lerp(viewPoint.localPosition, targetLocalPos, headbobSmooth * Time.deltaTime);
    }

    private void HandleWeaponSwayBob()
    {
        if (allGuns == null || allGuns.Length == 0) return;

        Gun g = allGuns[selectedGun];
        if (g == null || g.weaponPivot == null) return;

        Vector3 horizVel = charCon.velocity;
        horizVel.y = 0f;
        float moveAmount = Mathf.Clamp01(horizVel.magnitude / runSpeed);

        bool ads = g.canZoom && Input.GetMouseButton(1);
        float adsMul = ads ? 0.45f : 1f;

        float swayX = -mouseInput.y * g.swayAmount * adsMul;
        float swayY = mouseInput.x * g.swayAmount * adsMul;
        Quaternion swayRot = Quaternion.Euler(swayX, swayY, 0f);

        if (moveAmount > 0.01f && isGrounded)
            bobTimer += Time.deltaTime * g.bobFrequency * (0.5f + moveAmount);
        else
            bobTimer = Mathf.Lerp(bobTimer, 0f, 8f * Time.deltaTime);

        float bobSin = Mathf.Sin(bobTimer);
        float bobCos = Mathf.Cos(bobTimer * 2f);

        Vector3 bobPos = new Vector3(
            bobCos * g.bobAmplitude * 0.5f,
            Mathf.Abs(bobSin) * g.bobAmplitude,
            0f
        ) * moveAmount * adsMul;

        Quaternion bobRot = Quaternion.Euler(
            Mathf.Abs(bobSin) * g.bobRotation * moveAmount * adsMul,
            0f,
            bobCos * g.bobRotation * 0.6f * moveAmount * adsMul
        );

        firePosImpulse = Vector3.Lerp(firePosImpulse, Vector3.zero, g.fireShakeReturn * Time.deltaTime);
        fireRotImpulse = Vector3.Lerp(fireRotImpulse, Vector3.zero, g.fireShakeReturn * Time.deltaTime);

        Vector3 targetPos = weaponDefaultLocalPos + bobPos + firePosImpulse;
        Quaternion targetRot =
            weaponDefaultLocalRot *
            bobRot *
            swayRot *
            Quaternion.Euler(fireRotImpulse);

        g.weaponPivot.localPosition = Vector3.Lerp(g.weaponPivot.localPosition, targetPos, g.swaySmooth * Time.deltaTime);
        g.weaponPivot.localRotation = Quaternion.Slerp(g.weaponPivot.localRotation, targetRot, g.swaySmooth * Time.deltaTime);
    }

    private void TriggerFireShake()
    {
        if (allGuns == null || allGuns.Length == 0) return;

        Gun g = allGuns[selectedGun];
        if (g == null || g.weaponPivot == null) return;

        firePosImpulse += new Vector3(
            Random.Range(-g.fireShakePos, g.fireShakePos),
            Random.Range(-g.fireShakePos, g.fireShakePos),
            -g.kickBack
        );

        fireRotImpulse += new Vector3(
            -g.kickUpRot + Random.Range(-g.fireShakeRot, g.fireShakeRot),
            Random.Range(-g.fireShakeRot, g.fireShakeRot),
            Random.Range(-g.fireShakeRot, g.fireShakeRot)
        );
    }

    [PunRPC]
    public void DealDamage(string damager, int damageAmount, int actor)
    {
        TakeDamage(damager, damageAmount, actor);
    }

    public void TakeDamage(string damager, int damageAmount, int actor)
    {
        if (photonView.IsMine)
        {
            currentHealth -= damageAmount;

            if (currentHealth <= 0)
            {
                currentHealth = 0;
                PlayerSpawner.instance.Die(damager);

                if (MatchManager.instance != null)
                {
                    MatchManager.instance.UpdateStatsSend(actor, 0, 1);
                    MatchManager.instance.UpdateStatsSend(PhotonNetwork.LocalPlayer.ActorNumber, 1, 1);
                }
            }
            
            if (UIController.instance != null && UIController.instance.healthSlider != null)
            {
                UIController.instance.healthSlider.value = currentHealth;
            }
        }
    }

    public bool HealPlayer(int healAmount)
    {
        if (currentHealth >= maxHealth) return false; 

        currentHealth += healAmount;
        if (currentHealth > maxHealth) currentHealth = maxHealth;

        if (UIController.instance != null && UIController.instance.healthSlider != null)
            UIController.instance.healthSlider.value = currentHealth;

        return true;
    }

    public bool RestoreStamina(float staminaAmount)
    {
        if (staminaCounter >= maxStamina) return false; 

        staminaCounter += staminaAmount;
        if (staminaCounter > maxStamina) staminaCounter = maxStamina;

        if (UIController.instance != null && UIController.instance.staminaSlider != null)
            UIController.instance.staminaSlider.value = staminaCounter;

        return true;
    }
}