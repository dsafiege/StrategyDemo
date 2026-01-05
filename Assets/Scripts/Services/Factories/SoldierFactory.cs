using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoldierFactory
{
    public Soldier Create(
        GameObject prefab,
        Vector3 worldPos,
        Barrack owner,
        int index)
    {
        var go = Object.Instantiate(prefab, worldPos, Quaternion.identity);
        go.name = $"Soldier_{index + 1}";

        var soldier = go.GetComponent<Soldier>();

        if (soldier != null)
        {
            soldier.isBeginning = true;
        }
        else Debug.LogWarning("Spawned prefab missing Soldier component");

        owner.AddSoldier(soldier);

        return soldier;
    }
}

