using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface ICommandable
{
    IEnumerator IssueMoveCoroutine(Vector3 destination, bool clickOccupied, Building attackBuilding, bool clickSoldier, Soldier attackSoldier);
    IReadOnlyList<Soldier> GetSoldiers();
}

public class UnitGroup : ISelectable, ICommandable
{
    [SerializeField] protected List<Soldier> soldiers = new List<Soldier>();
    public IReadOnlyList<Soldier> Soldiers => soldiers;
    bool isTargeted = false;


    public void Add(Soldier s)
    {
        if (!soldiers.Contains(s))
            soldiers.Add(s);
    }

    public void Remove(Soldier s)
    {
        soldiers.Remove(s);

        if (soldiers.Count == 0) OnDestroy();
    }

    void OnDestroy()
    {
        SelectionManager.Instance?.ClearSelection(this);
    }

    public void OnHover()
    {
        foreach (var s in soldiers)
            s.OnOwnerHoverChanged(true);
    }

    public void OnHoverExit()
    {
        foreach (var s in soldiers)
            s.OnOwnerHoverChanged(false);
    }

    public void OnSelect()
    {
        foreach (var s in soldiers)
            s.OnOwnerSelectionChanged(true);
    }

    public void OnDeselect()
    {
        foreach (var s in soldiers)
            s.OnOwnerSelectionChanged(false);
    }

    public IEnumerator IssueMoveCoroutine(Vector3 destination, bool clickOccupied, Building attackBuilding, bool clickSoldier, Soldier attackSoldier)
    {
        // reset attack
        for (int i = 0; i < soldiers.Count; i++)
        {
            soldiers[i].attack = false;
        }
        if (soldiers.Count > 0)
        {
            Vector3 start = soldiers[0].transform.position;

            if (clickOccupied) SetSoldierAttackBuilding(clickOccupied, attackBuilding);
            else if (clickSoldier) SetSoldierAttackSoldier(clickSoldier, attackSoldier);
            PathfinderService.Instance.FindPathForUnits(start, destination, soldiers);

            yield break;
        }
    }

    private void SetSoldierAttackBuilding(bool clickOccupied, Building attackBuilding)
    {
        if (attackBuilding != null) {
            for (int i = 0; i < soldiers.Count; i++)
            {
                soldiers[i].attack = clickOccupied;
                soldiers[i].attackTargetBuilding = attackBuilding;
                soldiers[i].attackTargetSoldier = null;
            }
        }
    }

    private void SetSoldierAttackSoldier(bool clickSoldier, Soldier attackSoldier)
    {
        if (attackSoldier != null)
        {
            for (int i = 0; i < soldiers.Count; i++)
            {
                soldiers[i].attack = clickSoldier;
                soldiers[i].attackTargetBuilding = null;
                soldiers[i].attackTargetSoldier = attackSoldier;
            }
        }
    }

    public IReadOnlyList<Soldier> GetSoldiers()
    {
        return Soldiers;
    }

    public bool IsTargeted() { return isTargeted; }

    public void SetTargeted(bool targeted) { isTargeted = targeted; }


    /*public void Move(Vector3 destination)
    {
        foreach (var s in soldiers)
            s.MoveTo(destination);
    }*/
}

