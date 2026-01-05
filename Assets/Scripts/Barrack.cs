using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*public interface ISoldierContainer
{
    IReadOnlyList<Soldier> Soldiers { get; }
    void AddSoldier(Soldier s);
    void RemoveSoldier(Soldier s);
}*/

public class Barrack : Building, ICommandable
{
    public GameObject[] soldierTypePrefabs;
    public List<GameObject> soldierPrefabs = new();
    [SerializeField] protected List<Soldier> soldiers = new List<Soldier>();
    public UnitGroup Group { get; private set; }
    public IReadOnlyList<Soldier> Soldiers => soldiers;
    public GameObject bubble;
    bool hovered = false;
    bool selected = false;

    private float multiply = 3f;

    public float offset = 0f;
    public float magicOffset = 0f;

    protected List<List<Vector3>> soldierLocalPaths;

    protected override void Awake()
    {
        base.Awake();

        if (this.GetIsPreview()) bubble.SetActive(false);

        soldierLocalPaths = new List<List<Vector3>>();
        Group = new UnitGroup();
    }

    protected virtual void OnBarrackStart()
    {
        // Soldier 1
        soldierLocalPaths.Add(new List<Vector3> {
            //new Vector3(0f * multiply, -1f * multiply, 0f * multiply)
            new Vector3 (0f, -2.7f - offset, 0f)
        });

        // Soldier 2
        soldierLocalPaths.Add(new List<Vector3> {
            //new Vector3(0f * multiply, -0.75f * multiply, 0f * multiply),
            //new Vector3(-0.75f * multiply, -0.75f * multiply, 0f * multiply)

            new Vector3 (0f, -2.15f  - offset, 0f),
            new Vector3 (-2f - offset, -2.15f  - offset, 0f)
        });

        // Soldier 3
        soldierLocalPaths.Add(new List<Vector3> {
            //new Vector3(0f * multiply, -0.75f * multiply, 0f * multiply),
            //new Vector3(0.75f * multiply, -0.75f * multiply, 0f * multiply)

            new Vector3 (0f, -2.15f - offset, 0f),
            new Vector3 (2f + offset, -2.15f - offset, 0f)
        });

        // Soldier 4
        soldierLocalPaths.Add(new List<Vector3> {
            /*new Vector3(0f * multiply, -0.75f * multiply, 0f * multiply),
            new Vector3(-0.75f * multiply, -0.75f * multiply, 0f * multiply),
            new Vector3(-0.75f * multiply, 0f * multiply, 0f * multiply),
            new Vector3(-1f * multiply, 0f * multiply, 0f * multiply)*/

            new Vector3 (0f, -2.15f, 0f),
            new Vector3 (-2f - offset, -2.15f, 0f),
            new Vector3 (-2f - offset, -0.4f, 0f),
            new Vector3(-2.5f - offset,-0.4f,0f)
        });

        // Soldier 5
        soldierLocalPaths.Add(new List<Vector3> {
            /*new Vector3(0f * multiply, -0.75f * multiply, 0f * multiply),
            new Vector3(0.75f * multiply, -0.75f * multiply, 0f * multiply),
            new Vector3(0.75f * multiply, 0f * multiply, 0f * multiply),
            new Vector3(1f * multiply, 0f * multiply, 0f * multiply)*/

            new Vector3 (0f - offset, -2.15f, 0f),
            new Vector3 (2f - offset, -2.15f, 0f),
            new Vector3 (2f + offset, -0.4f, 0f),
            new Vector3(2.5f + offset,-0.4f,0f)
        });

        // Soldier 6
        soldierLocalPaths.Add(new List<Vector3> {
            /*new Vector3(0f * multiply, -0.75f * multiply, 0f * multiply),
            new Vector3(-0.75f * multiply, -0.75f * multiply, 0f * multiply),
            new Vector3(-0.75f * multiply, 0.75f * multiply, 0f * multiply)*/

            new Vector3 (0f, -2.15f, 0f),
            new Vector3 (2f + offset, -2.15f, 0f),
            new Vector3(2f + offset, 1.45f + magicOffset,0f)
        });

        // Soldier 7
        soldierLocalPaths.Add(new List<Vector3> {
            /*new Vector3(0f * multiply, -0.75f * multiply, 0f * multiply),
            new Vector3(0.75f * multiply, -0.75f * multiply, 0f * multiply),
            new Vector3(0.75f * multiply, 0.75f * multiply, 0f * multiply)*/

            new Vector3 (0f, -2.15f, 0f),
            new Vector3 (-2f - offset, -2.15f, 0f),
            new Vector3(-2f - offset, 1.45f + magicOffset,0f)
        });

        // Soldier 8
        soldierLocalPaths.Add(new List<Vector3> {
            /*new Vector3(0f * multiply, -0.75f * multiply, 0f * multiply),
            new Vector3(0.75f * multiply, -0.75f * multiply, 0f * multiply),
            new Vector3(0.75f * multiply, 0.75f * multiply, 0f * multiply),
            new Vector3(0f * multiply, 0.75f * multiply, 0f * multiply),
            new Vector3(0f * multiply, 1f * multiply, 0f * multiply)*/

            new Vector3 (0f, -2.15f - offset, 0f),
            new Vector3 (2f + offset, -2.15f - offset, 0f),
            new Vector3(2f + offset, 1.45f + offset,0f),
            new Vector3(0f, 1.45f + offset,0f),
            new Vector3(0f, 2.2f + (2*offset)-magicOffset,0f)

        });
    }
    void Start()
    {
        OnBarrackStart();
        foreach (var s in data.soldiers)
        {
            if (s == SoldierType.defaultSoldier)
                soldierPrefabs.Add(soldierTypePrefabs[0]);
            if (s == SoldierType.eliteSoldier)
                soldierPrefabs.Add(soldierTypePrefabs[1]);
            if (s == SoldierType.wizardSoldier)
                soldierPrefabs.Add(soldierTypePrefabs[2]);
        }
    }

    public IEnumerator IssueMoveCoroutine(Vector3 destination, bool clickOccupied, Building attackBuilding, bool clickSoldier, Soldier attackSoldier)
    {
        // reset attack
        for (int i = 0; i < soldiers.Count; i++)
        {
            soldiers[i].attack = false;
        }
        //AudioManager.Instance.PlaySFX("Walk", true);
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
        if (attackBuilding != null)
        {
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


    public List<List<Vector3>> GetLocalPaths()
    {
        return soldierLocalPaths;
    }

    public List<Vector3> GetPath(int i)
    {
        return soldierLocalPaths[i];
    }

    public void AddSoldier(Soldier s)
    {
        if (s == null) return;
        if (soldiers.Contains(s)) return;

        Group.Add(s);
        s.SetGroup(Group);

        soldiers.Add(s);
        s.SetOwner(this);
    }

    public void RemoveSoldier(Soldier s)
    {
        soldiers.Remove(s);
    }

    public bool IsSoldiersMoving()
    {
        for (int i = 0; i < soldiers.Count; i++)
        {
            if (soldiers[i].IsMoving()) return true;
        }
        return false;
    }
    public IReadOnlyList<Soldier> GetSoldiers()
    {
        return Soldiers;
    }
}
