using UnityEngine;
using TMPro;

public class PickupUI : MonoBehaviour
{
    public GameObject promptUI;
    public TextMeshProUGUI abilityPopup;
    public float popupDuration = 2f;

    private bool playerNearby = false;
    private Player player;

    void Update()
    {
        if (playerNearby && Input.GetKeyDown(KeyCode.E))
        {
            if (player != null)
            {
                player.hasMantisClaw = true;
            }

            if (promptUI != null) promptUI.SetActive(false);

            if (abilityPopup != null)
            {
                abilityPopup.gameObject.SetActive(true);
            
                Invoke(nameof(HidePopup), popupDuration);
            }

            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerNearby = true;
            player = collision.GetComponent<Player>();
            if (promptUI != null) promptUI.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerNearby = false;
            if (promptUI != null) promptUI.SetActive(false);
        }
    }

    void HidePopup()
    {
        if (abilityPopup != null)
            abilityPopup.gameObject.SetActive(false);
    }
}
