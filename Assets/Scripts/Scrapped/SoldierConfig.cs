using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Units/SoldierConfig")]
public class SoldierConfig : ScriptableObject
{
    public int maxHp;
    public int damage;
    public float speed;

    public GameObject prefab;
}

