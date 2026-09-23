using UnityEngine;

// Pantalla de "Objetos comprados": muestra solo las skins que el usuario
// actual ya compro, reutilizando la misma tarjeta (Sl_Skin) que la tienda.
// Como SkinCardUI ya sabe mostrarse como "Comprada" (ver RefreshButtonState
// en SkinCardUI.cs), no hace falta un prefab nuevo.
//
// Como ponerlo en la escena:
// 1) Crea un panel nuevo (ej. "P_Comprados") con un ScrollView/Content,
//    igual que el de la tienda.
// 2) Agrega este script a ese panel (o a un GameObject controlador) y
//    arrastra el Content y el mismo prefab Sl_Skin en el inspector.
// 3) Muestra/oculta P_Comprados con un boton, igual que P_Store.
public class PurchasedItemsUI : MonoBehaviour
{
    [SerializeField] private Transform contentParent;
    [SerializeField] private GameObject cardPrefab;
    [SerializeField] private GameObject emptyStateText; // opcional: "Todavia no compraste nada"

    private void OnEnable()
    {
        WaitForStoreManager();
    }

    private void WaitForStoreManager()
    {
        if (StoreManager.Instance != null)
        {
            StoreManager.Instance.OnPurchasedListChanged += Redraw;
            Redraw();
        }
        else
        {
            Invoke(nameof(WaitForStoreManager), 0.1f);
        }
    }

    private void OnDisable()
    {
        if (StoreManager.Instance != null)
            StoreManager.Instance.OnPurchasedListChanged -= Redraw;
    }

    private void Redraw()
    {
        if (contentParent == null || cardPrefab == null || StoreManager.Instance == null) return;

        foreach (Transform child in contentParent)
            Destroy(child.gameObject);

        bool tieneAlguna = false;

        foreach (var skin in StoreManager.Instance.GetPurchasedSkins())
        {
            tieneAlguna = true;
            var card = Instantiate(cardPrefab, contentParent);
            var skinCard = card.GetComponent<SkinCardUI>();
            skinCard.Setup(skin);
        }

        if (emptyStateText != null)
            emptyStateText.SetActive(!tieneAlguna);
    }
}