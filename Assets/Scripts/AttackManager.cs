using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AttackManager : MonoBehaviour
{
    // the preconditions ensure that the soldier is very close to a building (whether its the target building
    // or a building closest to the target building. so it should so smt like this:
    /*
     * fire AttackNearestBuilding
     * inside it: if building hp is zero: 1) call DestroySelf from Building script, 2)stop Attack animation, 3) fire FollowPath(targetBuilding
     * else: 1) find nearest building, 2) playAttackAnimation, 3) with each sword swing (maybe calculate it as a time interval) decrease Building hp by soldier damage
     * */
    float attackInterval = 1f;
    Vector2 dir;

    //////////////// SOLDIER-BUILDING ATTACK MANAGER//////////////////
    public Building ChooseTarget(Vector3 soldierPosition)
    {
        Vector3Int soldierCell = OccupancyManager.Instance.groundTileMap.WorldToCell(soldierPosition);
        Vector3Int? nearestOccupiedCell = FindNearestOccupiedCell(soldierCell);
        GameObject currentTarget;
        if (nearestOccupiedCell != null)
        {
            print("nearest cell is " + nearestOccupiedCell);
            currentTarget = OccupancyManager.Instance.GetOccupier((Vector3Int)nearestOccupiedCell);
            print("current target is " + currentTarget);
            Building currentB = null;
            if ((Building)currentTarget.GetComponent<Building>() != null)
                currentB = (Building)currentTarget.GetComponent<Building>();
            dir = GetAttackDirection(soldierCell, (Vector3Int)nearestOccupiedCell);
            return currentB;
        }

        return null;
    }

    public IEnumerator AttackBuilding(Building target, bool isMoving, int damage, Animator animator, UnitAudio soldierAudio)
    {
        soldierAudio.PlayAttack();
        while (target.data.hp > 0 && !isMoving)
        {
            if (dir != null)
            {
                animator.SetFloat("MoveX", dir.x);
                animator.SetFloat("MoveY", dir.y);

                animator.ResetTrigger("Attack");
                animator.SetTrigger("Attack");
            }

            yield return new WaitForSeconds(attackInterval);

            if (target == null)
            {
                soldierAudio.StopShortSource();
                yield break;
            }

            target.TakeDamage(damage);
        }
        soldierAudio.StopShortSource();

        //animator.ResetTrigger("Attack");
        //yield break;

        //if (mainTarget == target) // go back to idle animation, return 
    }

    public Vector3Int? FindNearestOccupiedCell(Vector3Int currentCell, int maxRadius = 5)
    {
        if (OccupancyManager.Instance.IsOccupied(currentCell))
            return currentCell;

        for (int r = 1; r <= maxRadius; r++)
        {
            for (int x = -r; x <= r; x++)
            {
                int y = r - Mathf.Abs(x);

                Vector3Int c1 = new Vector3Int(currentCell.x + x, currentCell.y + y, 0);
                Vector3Int c2 = new Vector3Int(currentCell.x + x, currentCell.y - y, 0);

                if (OccupancyManager.Instance.IsOccupied(c1))
                    return c1;

                if (OccupancyManager.Instance.IsOccupied(c2))
                    return c2;
            }
        }

        return null; // fallback
    }

    private Vector2 GetAttackDirection(Vector3Int soldierCell, Vector3Int nearestCell)
    {
        Vector3Int diff = soldierCell - nearestCell;

        if (Mathf.Abs(diff.x) > Mathf.Abs(diff.y))
            return new Vector2(Mathf.Sign(diff.x), 0); // left/right
        else
            return new Vector2(0, Mathf.Sign(diff.y)); // up/down
    }


    //////////////// SOLDIER - SOLDIER ATTACK MANAGER //////////////////////////
    public Soldier ChooseSoldierTarget(Soldier attacker, Vector3 soldierPosition)
    {
        Vector3Int soldierCell = OccupancyManager.Instance.groundTileMap.WorldToCell(soldierPosition);
        Vector3Int? nearestSoldierCell = FindNearestSoldiers(attacker,soldierCell);
        Soldier currentTarget;
        if (nearestSoldierCell != null)
        {
            print("nearest soldier cell is " + nearestSoldierCell);
            currentTarget = GetTargetSoldier(attacker,(Vector3Int)nearestSoldierCell);
            print("current target is " + currentTarget);

            //currentTarget.attackerSoldier = attacker;
            //currentTarget.DefendSelf();

            dir = GetAttackDirection(soldierCell, (Vector3Int)nearestSoldierCell);
            return currentTarget;
        }

        return null;
    }

    public IEnumerator AttackSoldier(Soldier attacker, Vector3 position, Soldier target, bool isMoving, int damage, Animator animator, UnitAudio soldierAudio)
    {
        soldierAudio.PlayAttack();
        Vector3Int cell = OccupancyManager.Instance.groundTileMap.WorldToCell(position);

        while (true)
        {
            if (isMoving)
            {
                soldierAudio.StopShortSource();
                yield break;
            }

            // If no target, try to find one
            if (target == null || target.hp <= 0)
            {
                var nearest = FindNearestSoldiers(attacker, cell);
                if (nearest == null)
                {
                    soldierAudio.StopShortSource();
                    yield break;
                }

                target = GetTargetSoldier(attacker, (Vector3Int)nearest);
                if (target == null)
                {
                    soldierAudio.StopShortSource();
                    yield break;
                }
            }

            // play attack animation
            if (dir != null)
            {
                animator.SetFloat("MoveX", dir.x);
                animator.SetFloat("MoveY", dir.y);
                animator.ResetTrigger("Attack");
                animator.SetTrigger("Attack");
            }

            yield return new WaitForSeconds(attackInterval);

            // movement interrupt during wait
            if (isMoving)
            {
                soldierAudio.StopShortSource();
                yield break;
            }

            target.TakeDamage(damage);
            if (target != null)
            {
                target.attackerSoldier = attacker;
                target.DefendSelf();
            }
            // if target died, loop will auto search next
        }
    }


    public Vector3Int? FindNearestSoldiers(Soldier attacker, Vector3Int currentCell, int maxRadius = 2)
    {

        for (int r = 1; r <= maxRadius; r++)
        {
            for (int x = -r; x <= r; x++)
            {
                int y = r - Mathf.Abs(x);

                Vector3Int c1 = new Vector3Int(currentCell.x + x, currentCell.y + y, 0);
                Vector3Int c2 = new Vector3Int(currentCell.x + x, currentCell.y - y, 0);

                if (CellHasSoldier(attacker, c1))
                    return c1;

                if (CellHasSoldier(attacker, c2))
                    return c2;
            }
        }

        return null;
    }

    public bool CellHasSoldier(Soldier attacker, Vector3Int cell)
    {
        Vector3 worldPos = OccupancyManager.Instance.groundTileMap.GetCellCenterWorld(cell);

        Collider2D[] overlaps = Physics2D.OverlapCircleAll(worldPos, 0.2f);

        foreach (var col in overlaps)
        {
            if (col.TryGetComponent<Soldier>(out Soldier s))
            {
                if (s.Group != attacker.Group)
                    return true;
            }
        }

        return false;
    }


    public Soldier GetTargetSoldier(Soldier attacker, Vector3Int cell)
    {
        Vector3 worldPos = OccupancyManager.Instance.groundTileMap.GetCellCenterWorld(cell);

        Collider2D[] overlaps = Physics2D.OverlapCircleAll(worldPos, 0.2f);

        foreach (var col in overlaps)
        {
            if (col.TryGetComponent<Soldier>(out Soldier s) &&
                s.Group != attacker.Group)
            {
                Debug.Log("Found target: " + s.name);
                return s;
            }
        }

        Debug.Log("No soldier found in tile " + cell);
        return null;
    }
}
