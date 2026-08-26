using UnityEngine;
using TMPro;
using UnityEngine.UI;
public class SkinCardUI : MonoBehaviour
{
    [SerializeField] private Image skinImage;
    [SerializeField] private Image rarity;
    [SerializeField] private TMP_Text skinName;
    [SerializeField] private TMP_Text price;

    public void Setup(SkinData skinData)
    {
        skinName.text = skinData.name;
        price.text = skinData.price.ToString();

        var sprite = Resources.Load<Sprite>("Skins/" + skinData.img);

        if (sprite != null )
            skinImage.sprite = sprite;
        else
            Debug.LogError("No se encontro la imagen: " +  skinData.img);

        int rarityIndex = skinData.rarity;
        Color rarityColor = Color.white;

        switch(rarityIndex)
        {
            case 0:
                rarityColor = Color.black; break;

            case 1:
                rarityColor = Color.purple; break;
            
            default: rarityColor = Color.white; break;
        }
        rarity.color = rarityColor;
    }
}
