using UnityEngine;

public class Card 
{
    public CardData cardData { get; private set; }
    public CardView cardView { get; private set; }
    public int playerIndex { get; set; }

    //Constructor
    public Card(CardData data)
    {
        cardData = data;
        
    }

    public void SetPlayerIndex(int index)
    {
        playerIndex = index;
    }
    public void SetCardView(CardView view)
    {
        cardView = view;
    }   
}
