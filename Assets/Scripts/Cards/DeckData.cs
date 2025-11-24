using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(fileName = "DeckData", menuName = "ScriptableObjects/DeckData")]
public class DeckData : ScriptableObject
{
    public List<CardData> cards;
}
