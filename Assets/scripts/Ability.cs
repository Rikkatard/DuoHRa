using UnityEngine;

// Společný základ schopností (úhyb, houpání, útok...). Všechny čtou hodnoty ze Stats.
public abstract class Ability : MonoBehaviour
{
    protected Stats stats;

    protected virtual void Awake()
    {
        stats = GetComponent<Stats>();
        if (stats == null)
            Debug.LogError("Chybí PlayerStats / NpcStats na " + name, this);
    }
}