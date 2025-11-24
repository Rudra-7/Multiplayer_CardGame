using UnityEngine;

[CreateAssetMenu(fileName = "New Ability", menuName = "ScriptableObjects/Ability Data")]
public class AbilityData : ScriptableObject
{
    public E_Abilities abilityType;
    public int value;
}
