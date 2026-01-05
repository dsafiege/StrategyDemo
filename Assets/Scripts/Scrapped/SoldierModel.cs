using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoldierModel
{
    // identity / ownership
    public Barrack Owner;
    public UnitGroup Group;

    // stats
    public float speed;
    public int damage;
    public int hp;
    public int maxHp;

    // movement / formation
    public bool isBeginning = true;
    public bool isMoving;
    public bool stopFormation = true;

    public Vector3 formationTarget;
    public Vector2 formationOffset;
    public int formationIndex;

    public Vector2 lastMoveDir = Vector2.down;

    // combat state
    public bool attack;
    public Building attackTargetBuilding;
    public SoldierController attackTargetSoldier;

    // selection
    public bool isSelected;

    public Barrack owner;
    public UnitGroup group;

    public SoldierModel(SoldierConfig config)
    {
        maxHp = config.maxHp;
        hp = maxHp;
        damage = config.damage;
        speed = config.speed;
    }
}

