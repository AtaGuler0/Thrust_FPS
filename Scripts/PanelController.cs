using UnityEngine;

public class PanelController : MonoBehaviour
{
    [Header("Kapatılacak Panel")]
    public GameObject targetPanel;

   
    public void ClosePanel()
    {
        if (targetPanel != null)
        {
            targetPanel.SetActive(false);
        }
        else
        {
            Debug.LogWarning("Uyarı: Kapatılacak panel Inspector'dan atanmamış!");
        }
    }
}