using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class PlacementController : MonoBehaviour
{
    public Camera mainCam;
    public Tilemap groundTilemap;
    public Transform previewParent; // where the previews are stored
    public Color validColor = new Color(0f, 1f, 0f, 0.6f);
    public Color invalidColor = new Color(1f, 0f, 0f, 0.6f);
    public CompositeCollider2D gameBoardCollider; 

    private BuildingData currentData; //current building data selected
    private GameObject previewInstance; //preview object on the cursor
    //private SpriteRenderer previewSprite; //the sprite of the preview on the cursor
    private Vector3Int currentCell; //current cell the cursor is on
    private GameObject currentPrefab;
    private Vector2 mouseWorld;

    SpriteRenderer[] previewSprite;

    List<Building> currentBuildings = new List<Building>();

    [SerializeField] private LayerMask soldierLayerMask; //for IsPlacementValid

    // Update is called once per frame
    void Update()
    {
        if (currentData == null) return;

        // THESE BELOW SHOULD ALL WORK AFTER STARTPLACEMENT() SINCE CURRENTDATA IS ONLY FILLED THERE.
        // mouse check
        mouseWorld = mainCam.ScreenToWorldPoint(Input.mousePosition);
        //mouseWorld.z = 0f;
        Vector3Int cell = groundTilemap.WorldToCell(mouseWorld); // pick current cell the mouse is standing on
        if (cell != currentCell)
        {
            currentCell = cell;
            UpdatePreviewPosition(cell);
        }

        if (Input.GetMouseButtonDown(0) && !gameBoardCollider.OverlapPoint(mouseWorld))
        {
            TryPlaceAt(cell);
        }

        if (gameBoardCollider.OverlapPoint(mouseWorld)) SetColor(false);

        if (Input.GetMouseButtonDown(1))
        {
            CancelPlacement();
        }
    }

    private void SetColor(bool valid)
    {

        for (int i = 0; i < previewSprite.Length; ++i)
        {

            if (valid) previewSprite[i].color = validColor;
            else previewSprite[i].color = invalidColor;
        }
    }

    public void StartPlacement (BuildingData data, GameObject prefab)
    {
        CancelPlacement();
        currentData = data;
        currentPrefab = prefab; // to later use it to instantiate the actual building
        //removes previous preview child
        foreach (Transform child in previewParent.transform)
        {
            GameObject.Destroy(child.gameObject);
        }
        previewInstance = Instantiate(prefab, previewParent);

        previewSprite = previewInstance.GetComponentsInChildren<SpriteRenderer>();

        SetColor(true);

        // disable the preview's collider
        var col = previewInstance.GetComponent<Collider2D>();
        if (col) col.enabled = false;

    }

    void UpdatePreviewPosition(Vector3Int originCell)
    {
        // world position of bottom-left cell center
        Vector3 originWorld =
            groundTilemap.GetCellCenterWorld(originCell);

        // convert cell size to world units
        Vector3 cellSize = groundTilemap.cellSize;

        // calculate offset from bottom-left to building center
        Vector3 centerOffset = new Vector3(
            (currentData.wholeSize.x - 1) * 0.5f * cellSize.x,
            (currentData.wholeSize.y - 1) * 0.5f * cellSize.y,
            0f
        );

        previewInstance.transform.position =
            originWorld + centerOffset;

        bool ok = IsPlacementValid(originCell);
        SetColor(ok);
    }


    bool IsPlacementValid(Vector3Int originCell)
    {
        if (!CheckMovement()) return false;

        int startX = originCell.x; // - padding;
        int endX = originCell.x + currentData.wholeSize.x; // + padding - 1;

        int startY = originCell.y; // - padding;
        int endY = originCell.y + currentData.wholeSize.y; // + padding - 1;

        for (int x = startX; x < endX; x++)
        {
            for (int y = startY; y < endY; y++)
            {
                // is the space occupied by another building?
                Vector3Int c = new Vector3Int(x, y, originCell.z);
                if (OccupancyManager.Instance.IsOccupied(c))
                    return false;

                // is there a soldier under the space?
                Vector3 worldPos = groundTilemap.GetCellCenterWorld(c);

                Collider2D hit = Physics2D.OverlapPoint(
                    worldPos,
                    soldierLayerMask
                );

                if (hit != null && hit.GetComponent<Soldier>() != null)
                    return false;
            }
        }

        return true;
    }

    void TryPlaceAt(Vector3Int originCell)
    {
        if (!IsPlacementValid(originCell))
        {
            AudioManager.Instance.PlaySFX("Cancel");
            return;
        }

        if (currentPrefab == null)
        {
            Debug.LogWarning("No prefab!");
            return;
        }

        AudioManager.Instance.PlaySFX("Click");

        Vector3 pos = new Vector3(
            Mathf.Round(previewInstance.transform.position.x * 1000f) / 1000f,
            Mathf.Round(previewInstance.transform.position.y * 1000f) / 1000f,
            0f
        );

        // BuildingFactory
        GameObject built = GameServices.BuildingFactory.CreateBuilding(
            currentPrefab,
            pos,
            currentData,
            originCell
        );

        var building = built.GetComponent<Building>();
        currentBuildings.Add(building);

        InfoPanelController.Instance.SetInfo(false);
        previewInstance.SetActive(false);

        previewInstance = null;
        currentData = null;
    }


    public void CancelPlacement()
    {
        if (previewInstance) Destroy(previewInstance);
        previewInstance = null;
        currentData = null;

        InfoPanelController.Instance.SetInfo(false);
    }

    public bool CheckMovement()
    {
        for (int i = 0; i < currentBuildings.Count; i++)
        {
            if (currentBuildings[i] is Barrack barrack && barrack.IsSoldiersMoving())
            {
                return false;
            }
        }
        return true;
    }
}