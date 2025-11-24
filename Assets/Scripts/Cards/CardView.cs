using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Unity.Netcode;

public class CardView : MonoBehaviour, IPointerClickHandler, IPointerDownHandler
{
    public Card card { get; private set; }
    public event Action<Card> OnCardSelected;
    [SerializeField] private CardViewData viewData;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }
    void Awake()
    {
        viewData.selectedVisualImage.gameObject.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        
    }
    public void OnPointerDown(PointerEventData eventData)
    {
        if(GameManager.Instance.ActivePlayerIndex.Value == (int)NetworkManager.Singleton.LocalClientId)
            SelectCard();
    }

    private void SelectCard()
    {
        OnCardSelected?.Invoke(card);
    }

    public void Bind(Card _card)
    {
        card = _card;
        card.SetCardView(this);
        if(card?.cardData != null)
        {
            viewData.cardNameText.text = card.cardData.cardName;
            viewData.cardCostText.text = card.cardData.cost.ToString();
            viewData.cardPowerText.text = card.cardData.power.ToString();

        }
    }

    public void SetSelectedVisuals(bool isSelected)
    {
        if(isSelected)
        {
            viewData.selectedVisualImage.gameObject.SetActive(true);
        }
        else
        {
            viewData.selectedVisualImage.gameObject.SetActive(false);
        }
    }
    
}

#region Card UI Representation Data
[System.Serializable]
public class CardViewData
{
   [Header("gameObject")]
    public GameObject cardPanel;

   [Header("Texts")]
    public TMP_Text cardNameText;
    public TMP_Text cardCostText;
    public TMP_Text cardPowerText;
    
    [Header("Images")]
    public Image selectedVisualImage;


}
#endregion
