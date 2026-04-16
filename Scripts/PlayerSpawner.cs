using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class PlayerSpawner : MonoBehaviour
{
    public static PlayerSpawner instance;

    public float respawnTime = 5f;
    public GameObject playerPrefab;
    public GameObject deathEffect; 
    
    private GameObject player;

    private void Awake()
    {
        instance = this;
    }

    void Start()
    {
        if(PhotonNetwork.IsConnected)
        {
            SpawnPlayer();
        }
    }

    public void SpawnPlayer()
    {
        Transform spawnPoint = SpawnManager.instance.GetSpawnPoint();
        player = PhotonNetwork.Instantiate(playerPrefab.name, spawnPoint.position, spawnPoint.rotation);
        
        Debug.Log("Oyuncu Spawnalandı: " + player.name);
    }

    public void Die(string damager)
    {
        Debug.Log("Die fonksiyonu tetiklendi. Vuran kişi: " + damager);

        if (UIController.instance != null && UIController.instance.deathText != null)
        {
            UIController.instance.deathText.text = "You were killed by " + damager;
        }
        else
        {
            Debug.LogError("UIController veya deathText referansı EKSİK!");
        }

        if(player != null)
        {
            Debug.Log("Player null değil, DieCo coroutine başlıyor.");
            StartCoroutine(DieCo());
        }
        else
        {
            Debug.LogError("HATA: PlayerSpawner içindeki 'player' değişkeni NULL. Bu yüzden Destroy çalışmıyor!");
        }
    }

    public IEnumerator DieCo() 
    {
        Debug.Log("DieCo başladı.");

        if (deathEffect != null)
        {
            PhotonNetwork.Instantiate(deathEffect.name, player.transform.position, Quaternion.identity);
        }
        else
        {
            Debug.LogError("HATA: deathEffect tanımlanmamış. Inspector'dan PlayerSpawner'a bir efekt sürükle!");
        }

        Debug.Log("Player yok ediliyor...");
        PhotonNetwork.Destroy(player);
        
        if (UIController.instance != null && UIController.instance.deathScreen != null)
        {
            UIController.instance.deathScreen.SetActive(true);
        }

        yield return new WaitForSeconds(respawnTime);

        if (UIController.instance != null && UIController.instance.deathScreen != null)
        {
            UIController.instance.deathScreen.SetActive(false);
        }

        Debug.Log("Oyuncu yeniden spawnlanıyor...");
        SpawnPlayer();
    }
}