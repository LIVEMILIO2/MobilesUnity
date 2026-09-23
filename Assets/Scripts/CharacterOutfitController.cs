using System;
using System.Collections.Generic;
using UnityEngine;

// Efecto visual de la tienda: cuando el usuario compra una skin, este
// script activa el objeto 3D asociado sobre el personaje (ej. comprar
// "Police" activa una esfera azul que hace de gorra sobre la cabeza).
//
// Como ponerlo en la escena:
// 1) Ten un modelo 3D del personaje (puede ser placeholder: una capsula).
// 2) Crea los props como hijos del personaje, ya bien ubicados
//    (ej. una esfera azul en la posicion de la cabeza para "Police"),
//    y DEJALOS DESACTIVADOS en el editor (checkbox del GameObject apagado).
// 3) Agrega este script a cualquier GameObject de la escena y en el
//    inspector arma la lista "Outfits": por cada fila, el "Skin Id" debe
//    ser EXACTAMENTE igual a la clave de esa skin en Firebase (el mismo
//    "id" que ya usa SkinData/StoreManager), y "Prop" es el objeto 3D
//    que hay que prender cuando la tenga comprada.
public class CharacterOutfitController : MonoBehaviour
{
    [Serializable]
    public class OutfitMapping
    {
        [Tooltip("Debe ser igual a la clave de la skin en Firebase (ej. \"Police\")")]
        public string skinId;

        [Tooltip("El objeto 3D que se prende cuando el usuario tiene esta skin (ej. la gorra esfera azul)")]
        public GameObject prop;
    }

    [SerializeField] private List<OutfitMapping> outfits = new List<OutfitMapping>();

    private void OnEnable()
    {
        // Al arrancar, todos los props empiezan apagados hasta que
        // sepamos que compras tiene el usuario.
        foreach (var outfit in outfits)
            if (outfit.prop != null) outfit.prop.SetActive(false);

        WaitForStoreManager();
    }

    private void WaitForStoreManager()
    {
        if (StoreManager.Instance != null)
        {
            StoreManager.Instance.OnPurchasedListChanged += RefreshOutfits;
            RefreshOutfits();
        }
        else
        {
            Invoke(nameof(WaitForStoreManager), 0.1f);
        }
    }

    private void OnDisable()
    {
        if (StoreManager.Instance != null)
            StoreManager.Instance.OnPurchasedListChanged -= RefreshOutfits;
    }

    private void RefreshOutfits()
    {
        if (StoreManager.Instance == null)
        {
            Debug.LogWarning("[OutfitController] StoreManager.Instance es null, no puedo revisar compras.");
            return;
        }

        Debug.Log("[OutfitController] Revisando outfits, tengo " + outfits.Count + " fila(s) configuradas.");

        foreach (var outfit in outfits)
        {
            if (outfit.prop == null)
            {
                Debug.LogWarning("[OutfitController] La fila con Skin Id '" + outfit.skinId + "' no tiene Prop asignado.");
                continue;
            }
            if (string.IsNullOrEmpty(outfit.skinId))
            {
                Debug.LogWarning("[OutfitController] Hay una fila con Prop '" + outfit.prop.name + "' pero sin Skin Id.");
                continue;
            }

            bool owns = StoreManager.Instance.OwnsSkin(outfit.skinId);
            Debug.Log("[OutfitController] Skin Id '" + outfit.skinId + "' -> comprada: " + owns);
            outfit.prop.SetActive(owns);
        }
    }
}