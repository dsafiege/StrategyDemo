using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using System;
using UnityEngine.UI;

/*public interface IMovable
{
    void FollowPath(List<Vector3> path);
}

public interface IAttackReceiver
{
    void SetAttackTarget(Building building);
}*/


public class Soldier : MonoBehaviour, IDamageable, IHealable
{
    public event Action Destroyed;
    [HideInInspector]
    //public ISoldierContainer ownerBarrack;
    public Barrack Owner { get; private set; }
    public UnitGroup Group;

    public float speed = 2.5f;
    public int damage = 5;
    public int hp = 10;
    public int maxHp;
    public float reachThreshold = 0.05f;
    public GameObject healthBarPrefab;
    private GameObject ui;
    //public void Attack(Vector3 target) { }

    private Queue<Vector3> pathQueue = new Queue<Vector3>();
    private Coroutine moveRoutine;
    private Highlightable highlight;

    bool isAutonomous => Owner == null;
    //Building attackTarget;

    public bool isBeginning = true;
    Vector3 formationTarget;
    public Vector2 formationOffset = Vector2.zero;
    public int formationIndex = 0;
    float waypointDelay;
    float nextWaypointTime;

    List<Color> originals = new();
    SpriteRenderer[] renderers;

    public bool isMoving = false;
    public bool isSelected = false;
    public bool stopFormation = true;
    Vector2 lastMoveDir = Vector2.down;
    //List<Soldier> nearbySoldiers = new List<Soldier>();

    public Animator animator;

    AttackManager attackManager;
    public bool attack = false;
    public Building attackTargetBuilding;
    public Soldier attackTargetSoldier;
    Coroutine attackCoroutine;

    public Soldier attackerSoldier;
    public Building attackerBuilding;
    public UnitAudio soldierAudio;



    private void Start()
    {
        Transform worldCanvas = UIManager.Instance.worldCanvas;
        ui = Instantiate(healthBarPrefab, worldCanvas);
        highlight = gameObject.GetComponent<Highlightable>();
        //ui.GetComponent<HealthBar>().SetMaxHealth(10);
        ui.GetComponent<FollowWorldTarget>().target = transform;
        ui.SetActive(false);

        renderers = GetComponentsInChildren<SpriteRenderer>();

        for (int i = 0; i < renderers.Length; i++)
            originals.Add(renderers[i].color);

        maxHp = hp;

        attackManager = this.gameObject.GetComponent<AttackManager>();
        //if (ownerBarrack.GetHovered()) OnHoverSingle();
        //if (ownerBarrack.GetSelected()) OnSelectSingle();
    }

    ///////////// MOVEMENT SEGMENT //////////////////////////
    public void FollowPath(List<Vector3> worldPath)
    {
        if (worldPath == null || worldPath.Count == 0)
        {
            animator.SetBool("IsMoving", false);
            isMoving = false;
            return;
        }
        //worldPath[worldPath.Count - 1] = worldPath[worldPath.Count - 1] + (Vector3)formationOffset;
        pathQueue.Clear();
        //print("THIS IS " + worldPath);
        foreach (var p in worldPath) pathQueue.Enqueue(p);

        //when the path is given, start processpath coroutine
        if (moveRoutine != null) StopCoroutine(moveRoutine);

        waypointDelay = formationIndex * 0.12f; // stagger factor
        nextWaypointTime = Time.time + waypointDelay;

        StopMovement();
        if (moveRoutine != null)
            StopCoroutine(moveRoutine);

        moveRoutine = StartCoroutine(ProcessPath());
        //moveRoutine = StartCoroutine(ProcessPath());
    }

    private IEnumerator ProcessPath()
    {
        soldierAudio.StopShortSource();
        soldierAudio.PlayWalk();
        animator.SetBool("IsMoving", true);
        isMoving = true;

        ForceStopAttack();

        //if (!isBeginning) {

        while (pathQueue.Count > 0)
        {
            Vector3 baseTarget = pathQueue.Peek();
            Vector3 target = baseTarget;

            while (true)
            {
                Vector3 toTarget = target - transform.position;
                float dist = toTarget.magnitude;
                if (dist < 0.01f)
                    break;
                if (dist <= reachThreshold)
                    break;

                Vector3 dir = toTarget / dist; // stable normalize

                float step = speed * Time.deltaTime;
                if (step > dist) step = dist;  // prevent overshoot

                transform.position += dir * step;

                if (step > 0.01f)
                {
                    lastMoveDir = new Vector2(dir.x, dir.y);
                    Vector3 animDir = CleanWalk(lastMoveDir);
                    animator.SetFloat("MoveX", animDir.x);
                    animator.SetFloat("MoveY", animDir.y);
                }

                yield return null;
            }

            pathQueue.Dequeue();
            if (pathQueue.Count == 0)
            {
                Vector3 animDir = CleanWalk(lastMoveDir);
                animator.SetBool("IsMoving", false); // we do this here for animations to stop
                animator.SetFloat("MoveX", animDir.x);
                animator.SetFloat("MoveY", animDir.y);

                if (!isBeginning)
                {
                    if (moveRoutine != null)
                        StopCoroutine(moveRoutine);

                    moveRoutine = StartCoroutine(MoveIntoFormation());
                    StartCoroutine(MoveIntoFormation());
                    yield break;
                }

                animator.SetBool("IsMoving", false);
                animator.SetFloat("MoveX", 0f);
                animator.SetFloat("MoveY", 0f);

                isBeginning = false;
                isMoving = false;

                soldierAudio.StopLongSource();

                yield break;
            }
            yield return null;
        }
    }

    private IEnumerator MoveIntoFormation()
    {
        stopFormation = false;
        animator.SetBool("IsMoving", true);
        isMoving = true;

        const float stopThreshold = 0.05f;

        soldierAudio.StopLongSource();
        AudioManager.Instance.PlaySFX("WalkEnd");

        while (true)
        {
            Vector3 toTarget = formationTarget - transform.position;
            float dist = toTarget.magnitude;

            if (dist <= stopThreshold)
                break;

            // direction (safe normalize)
            Vector3 desiredDir = toTarget / dist;

            // separation is optional – keep zero for now
            Vector3 separation = Vector3.zero;
            separation = Vector3.ClampMagnitude(separation, 0.3f);

            Vector3 finalDir = desiredDir + separation;
            if (finalDir.sqrMagnitude < 0.0001f)
            {
                yield return null;
                continue;
            }

            finalDir.Normalize();

            float step = speed * Time.deltaTime;
            if (step > dist) step = dist; // prevent overshoot

            transform.position += finalDir * step;

            // animate from ACTUAL movement direction
            animator.SetFloat("MoveX", finalDir.x);
            animator.SetFloat("MoveY", finalDir.y);

            yield return null;
        }

        // snap + idle
        transform.position = formationTarget;

        animator.SetBool("IsMoving", false);
        animator.SetFloat("MoveX", 0f);
        animator.SetFloat("MoveY", 0f);



        isMoving = false;

        yield return new WaitForSeconds(0.5f);
        stopFormation = true;



        if (attack) Attack();
    }

    //////////////////// ATTACK SEGMENT ////////////////////////////////////
    // the preconditions ensure that the soldier is very close to a building (whether its the target building
    // or a building closest to the target building. so it should so smt like this:
    /*
     * fire AttackNearestBuilding
     * inside it: if building hp is zero: 1) call DestroySelf from Building script, 2)stop Attack animation, 3) fire FollowPath(targetBuilding
     * else: 1) find nearest building, 2) playAttackAnimation, 3) with each sword swing (maybe calculate it as a time interval) decrease Building hp by soldier damage
     * */

    public void Attack()
    {
        if (attackTargetBuilding != null && attackTargetSoldier == null)
        {
            Building currentTarget = attackManager.ChooseTarget(transform.position);
            if (currentTarget != null)
                attackCoroutine = StartCoroutine(attackManager.AttackBuilding(currentTarget, isMoving, damage, animator, soldierAudio));
        }

        else if (attackTargetBuilding == null && attackTargetSoldier != null)
        {
            Soldier currentTarget = attackManager.ChooseSoldierTarget(this, transform.position);
            if (currentTarget != null)
            {
                currentTarget.attackerSoldier = this;
                attackCoroutine = StartCoroutine(attackManager.AttackSoldier(this, transform.position, currentTarget, isMoving, damage, animator, soldierAudio));
                currentTarget.DefendSelf();
            }
        }
        attack = false;
    }

    public void ForceStopAttack()
    {
        if (attackCoroutine != null)
            StopCoroutine(attackCoroutine);
    }

    public void DefendSelf()
    {
        if (attackerSoldier != null)
        {
            Soldier currentTarget = attackManager.ChooseSoldierTarget(this, transform.position);
            if (currentTarget != null)
            {
                attackCoroutine = StartCoroutine(attackManager.AttackSoldier(this, transform.position, currentTarget, isMoving, damage, animator, soldierAudio));
            }
        }
    }

    // this must come first before followpath,processpath,moveformation (PathfinderService ensures that)
    public void SetFormationTarget(Vector3Int cell, float angle, float radius, Vector3 ideal)
    {
        // 1. If ideal cell is FREE use it
        if (!OccupancyManager.Instance.IsOccupied(cell))
        {
            formationTarget = OccupancyManager.Instance.groundTileMap.GetCellCenterWorld(cell);
            return;
        }

        float step = Mathf.PI / 8f; // 22.5°

        // 2. Search left / right for FREE cells
        for (int i = 1; i <= 8; i++)
        {
            float offset = i * step;

            Vector3 left =
                cell +
                new Vector3(Mathf.Cos(angle + offset), Mathf.Sin(angle + offset), 0) * radius;

            Vector3Int leftCell =
                OccupancyManager.Instance.groundTileMap.WorldToCell(left);

            if (!OccupancyManager.Instance.IsOccupied(leftCell))
            {
                formationTarget =
                    OccupancyManager.Instance.groundTileMap.GetCellCenterWorld(leftCell);
                return;
            }

            Vector3 right =
                cell +
                new Vector3(Mathf.Cos(angle - offset), Mathf.Sin(angle - offset), 0) * radius;

            Vector3Int rightCell =
                OccupancyManager.Instance.groundTileMap.WorldToCell(right);

            if (!OccupancyManager.Instance.IsOccupied(rightCell))
            {
                formationTarget =
                    OccupancyManager.Instance.groundTileMap.GetCellCenterWorld(rightCell);
                return;
            }
        }

        // 3. Fallback: pull inward toward center (still continuous space)
        Vector3 inward =
            Vector3.Lerp(
                OccupancyManager.Instance.groundTileMap.GetCellCenterWorld(cell),
                ideal,
                0.6f
            );

        formationTarget = inward;
    }


    public void StopMovement()
    {
        if (moveRoutine != null)
            StopCoroutine(moveRoutine);

        isMoving = false;
        animator.SetBool("IsMoving", false);
    }

    private Vector3 CleanWalk(Vector3 dir)
    {
        Vector2 animDir = Vector2.zero;

        if (Mathf.Abs(dir.y) > Mathf.Abs(dir.x))
            animDir = new Vector2(0, Mathf.Sign(dir.y));
        else
            animDir = new Vector2(Mathf.Sign(dir.x), 0);
        return animDir;
    }

    public void TakeDamage(int dmg)
    {
        if (ui == null) return;
        ui.SetActive(true);
        hp -= dmg;
        ui.GetComponent<HealthBar>().SetHealth(hp);
        if (hp <= 0) DestroySoldier();
    }

    public void Heal(int heal)
    {
        if (ui == null) return;
        ui.SetActive(true);
        hp += heal;
        ui.GetComponent<HealthBar>().SetHealth(hp);
    }

    ////////////////// IHEALABLE ///////////////////////
    public Transform GetTransform()
    {
        return transform;
    }

    public int GetHP()
    {
        return hp;
    }

    public int GetMaxHP()
    {
        return maxHp;
    }

    public void SetBar(bool active)
    {
        ui.SetActive(active);
    }

    public List<Color> GetOriginalColors()
    {
        return originals;
    }

    public SpriteRenderer[] GetSpriteRenderers()
    {
        return renderers;
    }

    public Color GetSelectedColor()
    {

        foreach (Transform child in transform)
        {
            if (child.CompareTag("building"))
                return child.GetComponent<SpriteRenderer>().color;
        }

        return Color.white;
    }

    public bool IsSelected()
    {
        return isSelected;
    }

    /////////////////////////////////////////////

    void DestroySoldier()
    {
        Destroyed?.Invoke();
        Group.Remove(this);
        if (Owner != null)
            Owner.RemoveSoldier(this);

        StartCoroutine(FadeAndDestroy());
    }

    IEnumerator FadeAndDestroy()
    {
        isMoving = false;
        GetComponent<Collider2D>().enabled = false;

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        Image[] uiRenderers = ui.GetComponentsInChildren<Image>();

        float duration = 0.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, elapsed / duration);

            foreach (var sr in renderers)
            {
                Color c = sr.color;
                c.a = alpha;
                sr.color = c;
            }

            foreach (var ur in uiRenderers)
            {
                Color c = ur.color;
                c.a = alpha;
                ur.color = c;
            }

            yield return null;
        }
        Destroy(ui);
        Destroy(gameObject);
    }

    public void SetOwner(Barrack b) {
        Owner = b;

        Owner.HoverChanged += OnOwnerHoverChanged;
        Owner.SelectionChanged += OnOwnerSelectionChanged;
        Owner.Destroyed += OnOwnerDestroyed;
    }

    void OnOwnerDestroyed()
    {
        highlight.SetHover(false);
        highlight.SetSelected(false);
        ui.SetActive(false);
        Owner.HoverChanged -= OnOwnerHoverChanged;
        Owner.SelectionChanged -= OnOwnerSelectionChanged;
        Owner.Destroyed -= OnOwnerDestroyed;

        Owner = null;
    }

    void OnDestroy()
    {
        if (Owner == null) return;

        Owner.HoverChanged -= OnOwnerHoverChanged;
        Owner.SelectionChanged -= OnOwnerSelectionChanged;
    }

    public void OnOwnerHoverChanged(bool hovered)
    {
        highlight.SetHover(hovered);
    }

    public void OnOwnerSelectionChanged(bool selected)
    {
        if (ui != null && highlight != null && this != null)
        {
            ui.SetActive(selected);
            highlight.SetSelected(selected);
            isSelected = selected;
        }
    }

    public bool IsMoving() { return isMoving;}

    public void SetGroup(UnitGroup group)
    {
        Group = group;
        //Owner = null;
    }
}
