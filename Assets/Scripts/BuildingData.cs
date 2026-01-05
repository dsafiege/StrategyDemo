using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BuildingType
{
    Barrack,
    Heal,
    Attack
}
public enum SoldierType
{
    defaultSoldier,
    eliteSoldier,
    wizardSoldier
}

[CreateAssetMenu(fileName = "NewBuildingData", menuName = "Game/BuildingData")]
public class BuildingData : ScriptableObject
{
    //public Vector2Int offset = new Vector2Int(0, 0);
    public string buildingName;
    public BuildingType type;
    public Sprite previewSprite;
    public Vector2Int buildingSize;
    public Vector2Int wholeSize;
    public int hp;
    public SoldierType[] soldiers;
}

