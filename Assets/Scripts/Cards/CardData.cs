using UnityEngine;
[CreateAssetMenu(fileName = "New Card", menuName = "ScriptableObjects/Card Data")]
public class CardData : ScriptableObject
{
    public int id;
    public string cardName;
    public int cost;
    public int power;
    public AbilityData ability;


}
