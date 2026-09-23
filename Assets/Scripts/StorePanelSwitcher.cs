using UnityEngine;

// Alterna entre los paneles P_Store y P_Comprados (el panel de login lo
// sigue manejando AuthManager solo). Poner en cualquier GameObject de la
// escena y conectar los dos botones a ShowStore() / ShowPurchased().
public class StorePanelSwitcher : MonoBehaviour
{
    [SerializeField] private GameObject panelStore;
    [SerializeField] private GameObject panelComprados;

    public void ShowStore()
    {
        panelStore.SetActive(true);
        panelComprados.SetActive(false);
    }

    public void ShowPurchased()
    {
        panelStore.SetActive(false);
        panelComprados.SetActive(true);
    }
}
