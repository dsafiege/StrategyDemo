using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface ISoldierViewEffects
{
    void PlayMove(Vector2 dir);
    void StopMove(Vector2 idleDir);

    void PlayAttackRequest();
    void PlayDeath();
}

public class SoldierController
{
    private readonly SoldierModel model;
    private ISoldierViewEffects view;

    public SoldierController(SoldierModel model)
    {
        this.model = model;
    }

    public void BindView(ISoldierViewEffects view)
    {
        this.view = view;
    }

    public SoldierModel Model => model;

    public void ClearAttackIntent()
    {
        model.attack = false;
        model.attackTargetBuilding = null;
        model.attackTargetSoldier = null;
    }

    public void SetAttackBuilding(Building building)
    {
        if (building == null) return;

        model.attack = true;
        model.attackTargetBuilding = building;
        model.attackTargetSoldier = null;
    }

    public void SetAttackSoldier(SoldierController soldier)
    {
        if (soldier == null) return;

        model.attack = true;
        model.attackTargetBuilding = null;
        model.attackTargetSoldier = soldier;
    }

    // -------------------------
    // STATE QUERIES
    // -------------------------

    public bool IsMoving()
    {
        return model.isMoving;
    }

    public void SetGroup(UnitGroup group)
    {
        model.Group = group;
    }


// ---------- MOVEMENT ----------
public void SetFormationTarget(
        Vector3Int cell,
        float angle,
        float radius,
        Vector3 ideal)
    {
        if (!OccupancyManager.Instance.IsOccupied(cell))
        {
            model.formationTarget =
                OccupancyManager.Instance.groundTileMap.GetCellCenterWorld(cell);
            return;
        }

        float step = Mathf.PI / 8f;

        for (int i = 1; i <= 8; i++)
        {
            float offset = i * step;

            Vector3 left =
                cell + new Vector3(Mathf.Cos(angle + offset), Mathf.Sin(angle + offset)) * radius;

            Vector3Int leftCell =
                OccupancyManager.Instance.groundTileMap.WorldToCell(left);

            if (!OccupancyManager.Instance.IsOccupied(leftCell))
            {
                model.formationTarget =
                    OccupancyManager.Instance.groundTileMap.GetCellCenterWorld(leftCell);
                return;
            }

            Vector3 right =
                cell + new Vector3(Mathf.Cos(angle - offset), Mathf.Sin(angle - offset)) * radius;

            Vector3Int rightCell =
                OccupancyManager.Instance.groundTileMap.WorldToCell(right);

            if (!OccupancyManager.Instance.IsOccupied(rightCell))
            {
                model.formationTarget =
                    OccupancyManager.Instance.groundTileMap.GetCellCenterWorld(rightCell);
                return;
            }
        }

        model.formationTarget =
            Vector3.Lerp(
                OccupancyManager.Instance.groundTileMap.GetCellCenterWorld(cell),
                ideal,
                0.6f
            );
    }

    // ---------- COMBAT ----------
    public void RequestAttack()
    {
        model.attack = true;
        view?.PlayAttackRequest();
    }

    public void TakeDamage(int dmg)
    {
        model.hp -= dmg;
        if (model.hp <= 0)
            Die();
    }

    private void Die()
    {
        view?.PlayDeath();
    }
}

