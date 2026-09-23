using UnityEngine;
using Firebase;
using Firebase.Database;
using Firebase.Extensions;
using System.Collections.Generic;
using TMPro;
using Firebase.Auth;
using System;

public class StoreManager : MonoBehaviour
{
    [SerializeField] private Transform contentParent;
    [SerializeField] private GameObject cardPrefab;
    private DatabaseReference dbRoot;

    //Codigo nuevo

    [SerializeField] private TMP_Text coinText;

    private readonly Dictionary<string, SkinData> currentSkins = new Dictionary<string, SkinData>();
    private readonly HashSet<string> purchasedSkinsIDs = new HashSet<string>();
    public static StoreManager Instance { get; private set; }

    public int currentCoins { get; private set; }

    private string uid; //Si no hay sesion iniciada, es null
    public bool HasUser => uid != null;

    // Se dispara cada vez que cambia la lista de skins compradas
    // (login, logout o una compra nueva). Lo usan la pantalla de
    // "objetos comprados" y el controlador que pone/quita el modelo 3D.
    public event Action OnPurchasedListChanged;

    // Devuelve los datos completos (nombre, precio, imagen...) de cada
    // skin que el usuario actual ya compro.
    public IEnumerable<SkinData> GetPurchasedSkins()
    {
        foreach (var id in purchasedSkinsIDs)
        {
            if (currentSkins.TryGetValue(id, out var skin))
                yield return skin;
        }
    }

    // Para el efecto 3D: solo nos importa si tiene o no una skin puntual.
    public bool OwnsSkin(string skinID) => purchasedSkinsIDs.Contains(skinID);
    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    //aqui termina la primera seccion del codigo nuevo
    private void Start()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.Result != DependencyStatus.Available)
            {
                Debug.LogError("Firebase error: " + task.Result);
                return;
            }
            dbRoot = FirebaseDatabase.DefaultInstance.RootReference;
            dbRoot.Child("skins").ValueChanged += OnSkinsChanged;

            WaitForAuthManager();
        });
    }

    private void WaitForAuthManager()
    {
        if (AuthManager.Instance != null)
        {
            AuthManager.Instance.OnLoginStateChanged += OnloginStateChanged;
            OnloginStateChanged(AuthManager.Instance.CurrentUser);
        }
        else
        {
            Invoke(nameof(WaitForAuthManager), 0.1f);
        }
    }

    private void OnloginStateChanged(FirebaseUser user)
    {
        DetachPlayerListeners();

        uid = user != null ? user.UserId : null;

        purchasedSkinsIDs.Clear();
        currentCoins = 0;
        UpdateCoinsText();

        if (uid == null)
        {
            RedrawCards();
            OnPurchasedListChanged?.Invoke();
            return;
        }

        var coinsRef = dbRoot.Child("users").Child(uid).Child("coins");
        var purchasedRef = dbRoot.Child("users").Child(uid).Child("purchased");

        coinsRef.GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsCompleted && !task.IsFaulted && !task.Result.Exists)
                coinsRef.SetValueAsync(1000);
        });

        coinsRef.ValueChanged += OnCoinsChanged;
        purchasedRef.ValueChanged += OnPurchasedChanged;

    }


    private void DetachPlayerListeners()
    {
        if (dbRoot == null || uid == null) return;

        dbRoot.Child("users").Child(uid).Child("coins").ValueChanged -= OnCoinsChanged;
        dbRoot.Child("users").Child(uid).Child("purchased").ValueChanged -= OnPurchasedChanged;
    }

    private void OnPurchasedChanged(object sender, ValueChangedEventArgs args)
    {
        if (args.DatabaseError != null)
        {
            Debug.Log("Error leyendo monedas: " + args.DatabaseError.Message);
            return;
        }

        purchasedSkinsIDs.Clear();
        if (args.Snapshot != null)
        {
            foreach (var item in args.Snapshot.Children)
                purchasedSkinsIDs.Add(item.Key);
        }

        RedrawCards();
        OnPurchasedListChanged?.Invoke();
    }

    private void OnCoinsChanged(object sender, ValueChangedEventArgs args)
    {
        if (args.DatabaseError != null)
        {
            Debug.Log("Error leyendo monedas: " + args.DatabaseError.Message);
            return;
        }
        int coins = 0;
        if (args.Snapshot != null && args.Snapshot.Exists)
            int.TryParse(args.Snapshot.Value.ToString(), out coins);

        currentCoins = coins;
        UpdateCoinsText();
        RedrawCards();
    }

    private void UpdateCoinsText()
    {
        if (coinText != null) coinText.text = "Monedas: " + currentCoins;
    }

    private void RedrawCards()
    {
        if (contentParent == null || cardPrefab == null) return;

        foreach (Transform child in contentParent)
            Destroy(child.gameObject);

        foreach (var skin in currentSkins.Values)
        {
            var card = Instantiate(cardPrefab, contentParent);
            SkinCardUI skinCard = card.GetComponent<SkinCardUI>();
            skinCard.Setup(skin);
        }
    }

    private void OnSkinsChanged(object sender, ValueChangedEventArgs args)
    {
        if (args.DatabaseError != null)
        {
            Debug.LogError("Error leyendo" + args.DatabaseError);
            return;
        }

        currentSkins.Clear();
        if (args.Snapshot == null) return;

        foreach (var child in args.Snapshot.Children)
        {
            if (child.Value is IDictionary<string, object> dict)
            {
                var skin = SkinData.FromDictionary(child.Key, dict);
                currentSkins[skin.id] = skin;
            }
        }

        RedrawCards();

    }

    public bool IsPurchased(string skinID) => purchasedSkinsIDs.Contains(skinID);
    public void TryPurchasedSkin(string skinID, Action<bool, string> onComplete)
    {
        if (uid == null)
        {
            onComplete?.Invoke(false, "Tienes que iniciar sesion para comprar.");
            return;
        }

        if (!currentSkins.TryGetValue(skinID, out var skin))
        {
            onComplete?.Invoke(false, "Skin ya no disponible");
            return;
        }

        if (purchasedSkinsIDs.Contains(skinID))
        {
            onComplete?.Invoke(false, "Ya tienes esa skin");
            return;
        }
        var coinsRef = dbRoot.Child("users").Child(uid).Child("coins");

        coinsRef.RunTransaction(MutableData =>
        {
            int coins = 0;
            if (MutableData.Value != null)
                int.TryParse(MutableData.Value.ToString(), out coins);
            if (coins < skin.price)
                return TransactionResult.Abort();
            MutableData.Value = coins - skin.price;
            return TransactionResult.Success(MutableData);
        }).ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled)
            {
                // esto pasa cuando la transaccion devolvio Abort() por falta de saldo
                onComplete?.Invoke(false, "No hay monedas suficientes.");
                return;
            }

            if (task.IsFaulted)
            {
                // esto es otra cosa: reglas de Firebase, sin conexion, etc.
                Debug.LogError("Error comprando skin: " + task.Exception);
                onComplete?.Invoke(false, "Error al comprar, revisa las reglas de Firebase o tu conexion.");
                return;
            }

            dbRoot.Child("users").Child(uid).Child("purchased").Child(skinID).SetValueAsync(true).ContinueWithOnMainThread(_ =>
            {
                onComplete?.Invoke(true, "Compraste " + skin.name + '.');
            });
        });
    }
    private void OnDestroy()
    {
        if (dbRoot != null)
            dbRoot.Child("skins").ValueChanged -= OnSkinsChanged;
    }

}