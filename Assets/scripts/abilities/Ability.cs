using UnityEngine;

// Společný základ schopností (úhyb, houpání, útok...). Všechny čtou hodnoty ze Stats.
public abstract class Ability : MonoBehaviour
{
    protected Stats stats;

    protected virtual void Awake()
    {
        stats = GetComponent<Stats>();
       
           
    }
}