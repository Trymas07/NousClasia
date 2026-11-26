using UnityEngine;
using UnityEngine.InputSystem;

public class MemoryObelisk : MonoBehaviour
{
    private bool isPlayerInRange;

    private void Update()
    {
        if (isPlayerInRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (ObeliskManager.Instance != null && !ObeliskManager.Instance.IsMenuOpen && 
                LevelUpManager.Instance != null && !LevelUpManager.Instance.IsMenuOpen)
            {
                ObeliskManager.Instance.OpenMenu();
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerInRange = true;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerInRange = false;
            
            if (ObeliskManager.Instance != null) ObeliskManager.Instance.CloseMenu();
            if (LevelUpManager.Instance != null) LevelUpManager.Instance.CloseMenu();
        }
    }
}
