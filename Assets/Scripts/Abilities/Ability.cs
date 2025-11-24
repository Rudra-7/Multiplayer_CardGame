using UnityEngine;

public class Ability 
{
    public AbilityData abilityData { get; private set; }

    public Ability(AbilityData data)
    {
        abilityData = data;
    }
}
