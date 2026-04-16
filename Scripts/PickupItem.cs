using System.Collections;
using UnityEngine;
using Photon.Pun;

public class PickupItem : MonoBehaviourPun
{
    public enum PickupType { Health, Stamina }
    
    [Header("Pickup Settings")]
    public PickupType type;
    public int healthAmount = 25;
    public float staminaAmount = 3f;
    public float respawnTime = 15f; 

    [Header("References")]
    [Tooltip("Kutunun 3D modeli (gizlenip açılacak kısım)")]
    public GameObject visualModel; 
    [Tooltip("Kutunun tetikleyicisi (değmeyi algılayan Collider)")]
    public Collider pickupCollider; 

    private void OnTriggerEnter(Collider other)
    {
        
        if (other.CompareTag("Player"))
        {
            PlayerController player = other.GetComponent<PlayerController>();

            
            if (player != null && player.photonView.IsMine)
            {
                bool isCollected = false;

                
                if (type == PickupType.Health)
                {
                    isCollected = player.HealPlayer(healthAmount);
                }
                else if (type == PickupType.Stamina)
                {
                    isCollected = player.RestoreStamina(staminaAmount);
                }

                
                if (isCollected)
                {
                    
                    photonView.RPC("HideAndRespawnRPC", RpcTarget.All);
                }
            }
        }
    }

    [PunRPC]
    public void HideAndRespawnRPC()
    {
        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        
        visualModel.SetActive(false);
        pickupCollider.enabled = false;

        
        yield return new WaitForSeconds(respawnTime);

        
        visualModel.SetActive(true);
        pickupCollider.enabled = true;
    }
}