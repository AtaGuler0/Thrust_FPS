using UnityEngine;
using UnityEngine.UI;
using TMPro; 
using Photon.Pun;

public class UIController : MonoBehaviour
{
    public static UIController instance;

    [Header("Sliders")]
    public Slider weaponTempSlider;
    public Slider staminaSlider;
    public Slider weaponDrawSlider;
    public Slider healthSlider;

    [Header("UI Objects")]
    public GameObject overheatedMessage;

    public GameObject deathScreen;
    public TMP_Text deathText;
    public TMP_Text killsText, deathsText;

    public GameObject leaderboard;
    public LeaderboardPlayer leaderboardPlayerDisplay;

    public GameObject endScreen;
    public TMP_Text timerText;

    public GameObject optionsScreen;


    private void Awake()
    {
        instance = this;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ShowHideOptions();
        }

        
        if (optionsScreen.activeInHierarchy && Cursor.lockState != CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void ShowHideOptions()
    {
        if (!optionsScreen.activeInHierarchy)
        {
            optionsScreen.SetActive(true);
        }
        else
        {
            optionsScreen.SetActive(false);
            
            
            // Cursor.lockState = CursorLockMode.Locked;
            // Cursor.visible = false;
        }
    }

    public void ReturnToMainMenu()
    {
        PhotonNetwork.AutomaticallySyncScene = false;
        PhotonNetwork.LeaveRoom();
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}