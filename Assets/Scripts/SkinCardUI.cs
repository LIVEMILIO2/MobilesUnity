using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Una tarjeta individual: imagen, nombre, precio y boton de compra.
//
// La imagen NO se descarga de internet: ya esta adentro de Unity, en
// Assets/Resources/Skins/. El nombre del archivo debe ser igual al campo
// "spriteName" que viene de Firebase (sin la extension .png).
//
// Ponlo en un prefab con: Image, Text (nombre), Text (precio), Button con
// su propio Text (para la etiqueta "Comprar" / "Comprada" / "Sin saldo").
public class SkinCardUI : MonoBehaviour
{
    [SerializeField] private Image skinImage;
    [SerializeField] private Image rarity;
    [SerializeField] private TMP_Text skinName;
    [SerializeField] private TMP_Text price;
    [SerializeField] private Button buyButton;
    [SerializeField] private TMP_Text buyButtonLabel;

    private SkinData skin;

    public void Setup(SkinData skin)
    {
        this.skin = skin;

        skinName.text = skin.name;
        price.text = skin.price + " monedas";

        var sprite = Resources.Load<Sprite>("Skins/" + skin.img);

        if (sprite != null)
            skinImage.sprite = sprite;
        else
            Debug.LogError("No se encontro la imagen: " + skin.img);

        buyButton.onClick.RemoveAllListeners();
        buyButton.onClick.AddListener(OnBuyClicked);

        RefreshButtonState();
    }

    // decide que dice el boton y si se puede apretar, segun si hay sesion,
    // si ya la compro, o si le alcanzan las monedas
    private void RefreshButtonState()
    {
        var store = StoreManager.Instance;

        if (store == null || !store.HasUser)
        {
            SetButton("Inicia sesion", false);
            return;
        }

        if (store.IsPurchased(skin.id))
        {
            SetButton("Comprada", false);
            return;
        }

        bool canAfford = store.currentCoins >= skin.price;
        SetButton(canAfford ? "Comprar" : "Sin saldo", canAfford);
    }

    private void SetButton(string label, bool interactable)
    {
        if (buyButtonLabel != null) buyButtonLabel.text = label;
        buyButton.interactable = interactable;
    }

    private void OnBuyClicked()
    {
        buyButton.interactable = false;

        StoreManager.Instance.TryPurchasedSkin(skin.id, (success, message) =>
        {
            Debug.Log("[SkinCardUI] " + message);

            if (!success)
            {
                // si fallo (sin saldo, sin sesion, error de permisos, etc.)
                // el boton no debe quedar trabado: volvemos a calcular su
                // estado real y mostramos el motivo un momento.
                RefreshButtonState();
                if (buyButtonLabel != null) buyButtonLabel.text = message;
            }
            // si tuvo exito no hace falta tocar el boton a mano: comprar
            // cambia las monedas y "purchased" en Firebase, y eso hace que
            // StoreManager vuelva a dibujar toda la tienda
        });
    }
}