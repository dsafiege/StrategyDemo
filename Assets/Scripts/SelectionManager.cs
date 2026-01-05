using System.Collections;
using System.Collections.Generic;
using UnityEngine.Tilemaps;
using UnityEngine.EventSystems;
using UnityEngine;

public class SelectionManager : MonoBehaviour
{
    public static SelectionManager Instance;
    public GameObject previewParent;
    public Tilemap groundTilemap;
    public GameObject pausePanel;
    Camera cam;

    ISelectable hoveredRoot;
    ISelectable selectedRoot;

    bool previewHasActiveChild = false;

    Coroutine issueRoutine;

    [SerializeField] private float rightClickCooldown = 0.7f;
    private float nextRightClickTime = 0f;

    List<Soldier> selectedSoldiers = new();
    bool clickSoldier = false;
    Soldier s;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        cam = Camera.main;
    }

    void Update()
    {
        foreach (Transform child in previewParent.transform)
        {
            if (child.gameObject.activeSelf)
            {
                previewHasActiveChild = true;
                return;
            }
        }

        if (pausePanel.activeSelf)
            return;

        HandleHover();
        HandleSelection();

        HandleRightClickCommand();
    }

    //   RAYCAST ROOT RESOLVER
    ISelectable ResolveSelectionRoot()
    {
        Vector2 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(mouseWorld, Vector2.zero);

        if (!hit)
            return null;

        // soldier: return its owner / group
        if (hit.collider.TryGetComponent<Soldier>(out var soldier))
        {
            if (soldier != null && soldier.Owner != null)
                return soldier.Owner;

            return soldier.Group;
        }

        // building / barrack / other selectable
        if (hit.collider.TryGetComponent<ISelectable>(out var selectable))
            return selectable;

        return null;
    }

    //        HOVER
    void HandleHover()
    {
        // clear destroyed hover
        if (hoveredRoot != null && !IsAlive(hoveredRoot))
        {
            hoveredRoot = null;
        }

        var root = ResolveSelectionRoot();

        // normalize destroyed results
        if (root != null && !IsAlive(root))
            root = null;

        if (root == hoveredRoot)
            return;

        hoveredRoot?.OnHoverExit();
        hoveredRoot = root;
        hoveredRoot?.OnHover();
    }


    //       SELECTION
    void HandleSelection()
    {
        if (!Input.GetMouseButtonDown(0))
            return;

        // clear destroyed selection
        if (selectedRoot != null && !IsAlive(selectedRoot))
            selectedRoot = null;

        var root = ResolveSelectionRoot();

        // normalize destroyed hit
        if (root != null && !IsAlive(root))
            root = null;

        if (root == selectedRoot)
            return;

        selectedRoot?.OnDeselect();

        selectedRoot = root;
        selectedRoot?.OnSelect();

        HandleSelectionUI(selectedRoot);
    }


    //   UI SEPARATION (MVC)
    void HandleSelectionUI(ISelectable selectable)
    {
        // deselect clears panel
        if (selectable == null)
        {
            InfoPanelController.Instance.SetInfo(false);
            return;
        }

        // building selected: show building info
        if (selectable is Building buildingView)
        {
            OnBuildingSelected(buildingView);
            return;
        }

        // unit group / barracks / others
        if (selectable is ICommandable commandable)
        {
            OnCommandableSelected(commandable);
            return;
        }

        InfoPanelController.Instance.SetInfo(false);
    }

    //     NEW CALLBACKS
    public void OnBuildingSelected(Building building)
    {
        // UI logic lives here now
        InfoPanelController.Instance.AssignInfo(building.data);
    }

    public void OnCommandableSelected(ICommandable group)
    {
        // placeholder if you later add unit-group UI
        InfoPanelController.Instance.SetInfo(false);
    }

    //     RIGHT CLICK MOVE
    void HandleRightClickCommand()
    {
        if (!Input.GetMouseButtonDown(1))
            return;

        if (Time.time < nextRightClickTime)
            return;

        nextRightClickTime = Time.time + rightClickCooldown;

        Vector3 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(mouseWorld, Vector2.zero);

        Vector3Int cell = groundTilemap.WorldToCell(mouseWorld);
        Vector3Int? freeCell = FindNearestFreeCell(cell);

        if (!freeCell.HasValue)
            return;

        Vector3Int targetCell = (Vector3Int)freeCell;

        if (!groundTilemap.cellBounds.Contains(targetCell))
            return;

        if (hit.collider != null && hit.collider.GetComponent<Soldier>() != null)
        {
            s = hit.collider.GetComponent<Soldier>();
            clickSoldier = true;
        }

        IssueMove(targetCell, cell);
    }

    //       ISSUE MOVE
    public void IssueMove(Vector3Int targetCell, Vector3Int originalCell)
    {
        if (selectedRoot == null)
            return;

        if (selectedRoot is ICommandable commandable)
        {
            bool clickOccupied = OccupancyManager.Instance.IsOccupied(originalCell);

            Building b = null;
            if (clickOccupied)
            {
                GameObject built = OccupancyManager.Instance.GetOccupier(originalCell);
                b = built.GetComponent<Building>();
            }

            bool block = false;

            selectedSoldiers = new List<Soldier>(commandable.GetSoldiers());

            foreach (var s in selectedSoldiers)
            {
                if (!s.stopFormation) return;

                Vector3Int soldierCell = Vector3Int.zero;
                if (s != null) soldierCell = groundTilemap.WorldToCell(s.transform.position);

                if (s.IsMoving() && OccupancyManager.Instance.IsOccupied(soldierCell))
                {
                    block = true;
                    break;
                }
            }

            if (clickOccupied && block)
                return;

            if (issueRoutine != null)
                StopCoroutine(issueRoutine);

            issueRoutine = StartCoroutine(
                commandable.IssueMoveCoroutine(
                    targetCell,
                    clickOccupied,
                    b,
                    clickSoldier,
                    s
                )
            );
        }
    }

    //    FIND FREE CELL
    public Vector3Int? FindNearestFreeCell(Vector3Int clickedCell, int maxRadius = 10)
    {
        if (!OccupancyManager.Instance.IsOccupied(clickedCell))
            return clickedCell;

        for (int r = 1; r <= maxRadius; r++)
        {
            for (int x = -r; x <= r; x++)
            {
                int y = r - Mathf.Abs(x);

                Vector3Int c1 = new Vector3Int(clickedCell.x + x, clickedCell.y + y, 0);
                Vector3Int c2 = new Vector3Int(clickedCell.x + x, clickedCell.y - y, 0);

                if (!OccupancyManager.Instance.IsOccupied(c1))
                    return c1;

                if (!OccupancyManager.Instance.IsOccupied(c2))
                    return c2;
            }
        }

        return null;
    }

    bool IsAlive(object obj)
    {
        if (obj == null)
            return false;

        if (obj is UnityEngine.Object uo)
            return uo != null; // unity fake null check

        return true;
    }

    public void ClearSelection(ISelectable s)
    {
        if (selectedRoot == s)
            selectedRoot = null;

        if (hoveredRoot == s)
            hoveredRoot = null;
    }
}

/*public class SelectionManager : MonoBehaviour
{
    public static SelectionManager Instance;
    public GameObject previewParent;
    public Tilemap groundTilemap;
    Camera cam;

    ISelectable hoveredRoot;
    ISelectable selectedRoot;
    bool previewHasActiveChild = false;

    Coroutine issueRoutine;

    [SerializeField] private float rightClickCooldown = 0.7f;
    private float nextRightClickTime = 0f;


    List<Soldier> selectedSoldiers = new();
    bool clickSoldier = false;
    Soldier s;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        cam = Camera.main;
    }

    void Update()
    {

        //clickCooldownTimer -= Time.deltaTime;

        foreach (Transform child in previewParent.transform)
        {
            if (child.gameObject.activeSelf)
            {
                previewHasActiveChild = true;
                return;
            }
        }
        HandleHover();
        HandleSelection();

        if (Input.GetMouseButtonDown(1))
        {


            if (Time.time < nextRightClickTime)
                return;

            nextRightClickTime = Time.time + rightClickCooldown;

            Vector3 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
            RaycastHit2D hit = Physics2D.Raycast(mouseWorld, Vector2.zero);
            Vector3Int cell = groundTilemap.WorldToCell(mouseWorld);

            Vector3Int? freeCell = FindNearestFreeCell(cell);

            if (!freeCell.HasValue) return;

            Vector3Int targetCell = (Vector3Int)freeCell;

            if (!groundTilemap.cellBounds.Contains(targetCell)) return; //clicked outside the ground

            if (hit.collider != null)
                if (hit.collider.GetComponent<Soldier>() != null)
                {
                    s = hit.collider.GetComponent<Soldier>();
                    clickSoldier = true;
                }
                    
            IssueMove(targetCell, cell);

            
        }
    }


    ISelectable ResolveSelectionRoot()
    {
        Vector2 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(mouseWorld, Vector2.zero);

        if (!hit)
            return null;

        // soldier to barrack interaction
        if (hit.collider.TryGetComponent<Soldier>(out var soldier))
            if (soldier != null && soldier.Owner != null)
                return soldier.Owner;
            else
                return soldier.Group;


        // direct building / barrack
        if (hit.collider.TryGetComponent<ISelectable>(out var selectable))
            return selectable;

        return null;
    }



    void HandleHover()
    {
        var root = ResolveSelectionRoot();

        if (root == hoveredRoot)
            return;

        hoveredRoot?.OnHoverExit(); //if not null -> exit hover
        hoveredRoot = root;         // check if root is null now
        hoveredRoot?.OnHover();     // if not null -> color current root(if it's the same, the if above will return before getting here)
    }

    void HandleSelection()
    {
        if (!Input.GetMouseButtonDown(0))
            return;

        var root = ResolveSelectionRoot();

        if (root == selectedRoot)
            return;

        selectedRoot?.OnDeselect();
        selectedRoot = root;
        selectedRoot?.OnSelect();
    }

    public void IssueMove(Vector3Int targetCell, Vector3Int originalCell) //, Building target)
    {
        if (selectedRoot == null) return;

        if (selectedRoot is ICommandable commandable)
        {
            // if the right-clicked cell is within the confines of isOccupied, don't allow repeated clicks ON ISOCCUPIED CELLS unless the movement is done.
            bool clickOccupied = OccupancyManager.Instance.IsOccupied(originalCell);
            Building b = null;
            if (clickOccupied)
            {
                GameObject built = OccupancyManager.Instance.GetOccupier(originalCell);
                b = built.GetComponent<Building>();
            }
            bool block = false;
            selectedSoldiers = new List<Soldier>(commandable.GetSoldiers());
            foreach (var s in selectedSoldiers)
            {
                if (!s.stopFormation) return;
                Vector3Int soldierCell = groundTilemap.WorldToCell(s.transform.position);
                if (s.IsMoving() && OccupancyManager.Instance.IsOccupied(soldierCell))   // if a soldier is still moving AND is in occupied territory
                {
                    block = true;
                    break;
                }
            }

            if (clickOccupied && block)
            {
                return;
            }

            if (issueRoutine != null)
            {
                StopCoroutine(issueRoutine);
            }
   
            issueRoutine = StartCoroutine(commandable.IssueMoveCoroutine(targetCell, clickOccupied, b, clickSoldier, s));
        }
            //barrack.IssueMoveCommand(worldPos); //, target);
    }

    public Vector3Int? FindNearestFreeCell(Vector3Int clickedCell, int maxRadius = 10)
    {
        if (!OccupancyManager.Instance.IsOccupied(clickedCell))
            return clickedCell;

        for (int r = 1; r <= maxRadius; r++)
        {
            for (int x = -r; x <= r; x++)
            {
                int y = r - Mathf.Abs(x);

                Vector3Int c1 = new Vector3Int(clickedCell.x + x, clickedCell.y + y, 0);
                Vector3Int c2 = new Vector3Int(clickedCell.x + x, clickedCell.y - y, 0);

                if (!OccupancyManager.Instance.IsOccupied(c1))
                    return c1;

                if (!OccupancyManager.Instance.IsOccupied(c2))
                    return c2;
            }
        }

        return null;
    }*/

/*public void ReplaceSelectionRoot(ISelectable oldRoot, ISelectable newRoot)
{
    if (hoveredRoot == oldRoot)
    {
        hoveredRoot.OnHoverExit();
        hoveredRoot = newRoot;
        hoveredRoot?.OnHover();
    }

    if (selectedRoot == oldRoot)
    {
        selectedRoot.OnDeselect();
        selectedRoot = newRoot;
        selectedRoot?.OnSelect();
    }
}*/

/*public void IssueMove(Vector3 worldPos, Building target)
{
    List<Vector3> path =
        PathfinderService.Instance.FindPathForUnits(worldPos);

    foreach (var soldier in selectedRoot)
    {
        soldier.SetAttackTarget(target);
        soldier.FollowPath(path);
    }
}*/
/*void UpdateHoveredSoldiers(ISelectable root, bool on)
{
    selectedSoldiers.Clear();

    if (root is Barrack barrack)
    {
        if (barrack.Soldiers == null) return;
        selectedSoldiers.AddRange(barrack.Soldiers);

        foreach (var s in selectedSoldiers)
            s.SetHover(on);
    }
}

void UpdateSelectedSoldiers(ISelectable root, bool on)
{
    selectedSoldiers.Clear();

    if (root is Barrack barrack)
    {
        if (barrack.Soldiers == null) return;
        selectedSoldiers.AddRange(barrack.Soldiers);

        foreach (var s in selectedSoldiers)
            s.SetSelected(on);
    }
}

void ClearSelection()
{
    selectedRoot?.OnDeselect();
    selectedRoot = null;

    foreach (var s in selectedSoldiers)
        s.SetSelected(false);

    selectedSoldiers.Clear();
}*/

//}


/*public GameObject previewParent;
//SpawnController hoveredBarrack;
//SpawnController selectedBarrack;
ISelectable hovered;
ISelectable selected;
void ()
{
    if (HasAnyActiveChild(previewParent)) return;
    ISelectable current = ResolveSelectableUnderMouse();
    HandleHover(current);
    HandleClick(current);
}

ISelectable ResolveSelectableUnderMouse()
{
    Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
    RaycastHit2D hit = Physics2D.GetRayIntersection(ray);

    if (hit.collider == null)
        return null;

    // so the manager doesn't detect bubble
    if (hit.collider.gameObject.transform.parent != null)
        return null;

    return hit.collider.GetComponentInParent<ISelectable>();
}

void HandleHover(ISelectable current)
{
    if (current == hovered)
        return;

    // exit old hover
    if (hovered != null && hovered != selected)
        hovered.OnHoverExit();

    hovered = current;

    // enter new hover
    if (hovered != null && hovered != selected)
        hovered.OnHover();
}

void HandleClick(ISelectable current)
{
    if (!Input.GetMouseButtonDown(0))
        return;

    // clicked empty space, deselect
    if (current == null)
    {
        if (selected != null)
        {
            selected.OnDeselect();
            selected = null;
        }
        return;
    }

    // clicked on the same object, do nothing
    if (current == selected)
        return;

    // else, change selection
    if (selected != null)
        selected.OnDeselect();

    selected = current;
    selected.OnSelect();
}



bool HasAnyActiveChild(GameObject parent)
{
    foreach (Transform child in parent.transform)
    {
        if (child.gameObject.activeInHierarchy)
            return true;
    }
    return false;
}
}*/



/*void HandleHover(SpawnController b)
{
    if (b == hoveredBarrack) return;

    if (hoveredBarrack != null && hoveredBarrack != selectedBarrack)
        ClearHover();

    hoveredBarrack = b;

    if (b != null && b != selectedBarrack)
        ApplyHover(b);
}

void HandleClick()
{
    if (!Input.GetMouseButtonDown(0)) return;

    // Clicked on nothing, deselect
    if (hoveredBarrack == null)
    {
        ClearSelection();
        return;
    }

    SelectBarrack(hoveredBarrack);
}

void SelectBarrack(SpawnController b)
{
    if (selectedBarrack == b) return;

    ClearSelection();

    selectedBarrack = b;
    ApplySelection(b);
}


void ApplyHover(SpawnController b)
{
    if (!b) return;

    b.GetComponent<Highlightable>().Highlight(Color.yellow);

    foreach (var s in b.soldiers)
        s.GetComponent<Highlightable>().Highlight(Color.yellow);
}

void ApplySelection(SpawnController b)
{
    if (!b) return;

    b.GetComponent<Highlightable>().Highlight(Color.cyan);

    foreach (var s in b.soldiers)
        s.GetComponent<Highlightable>().Highlight(Color.cyan);
}

void ClearHover()
{
    if (!hoveredBarrack) return;

    hoveredBarrack.GetComponent<Highlightable>().Clear();

    foreach (var s in hoveredBarrack.soldiers)
        s.GetComponent<Highlightable>().Clear();

    hoveredBarrack = null;
}

void ClearSelection()
{
    if (selectedBarrack == null) return;

    selectedBarrack.GetComponent<Highlightable>().Clear();

    foreach (var s in selectedBarrack.soldiers)
        s.GetComponent<Highlightable>().Clear();

    selectedBarrack = null;
}*/


