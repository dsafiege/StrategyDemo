using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class BuildingFactory
{
    public GameObject CreateBuilding(
        GameObject prefab,
        Vector3 worldPosition,
        BuildingData data,
        Vector3Int originCell)
    {
        GameObject built = Object.Instantiate(prefab, worldPosition, Quaternion.identity);
        built.transform.localScale = Vector3.one;

        var building = built.GetComponent<Building>();
        if (building != null)
            building.data = data;

        RegisterPlacementOccupancy(built, data, originCell);
        RegisterMovementOccupancy(built, data, originCell);

        return built;
    }

    private void RegisterPlacementOccupancy(GameObject built, BuildingData data, Vector3Int originCell)
    {
        for (int x = 0; x < data.wholeSize.x; x++)
        {
            for (int y = 0; y < data.wholeSize.y; y++)
            {
                OccupancyManager.Instance.SetOccupied(
                    new Vector3Int(originCell.x + x, originCell.y + y, originCell.z),
                    built
                );
            }
        }
    }

    private void RegisterMovementOccupancy(GameObject built, BuildingData data, Vector3Int originCell)
    {
        Vector3Int centerCell = new Vector3Int(
            originCell.x + data.wholeSize.x / 2,
            originCell.y + data.wholeSize.y / 2,
            originCell.z
        );

        int halfX = data.buildingSize.x / 2;
        int halfY = data.buildingSize.y / 2;

        for (int x = -halfX; x < data.buildingSize.x - halfX; x++)
        {
            for (int y = -halfY; y < data.buildingSize.y - halfY; y++)
            {
                Vector3Int c = new Vector3Int(
                    centerCell.x + x,
                    centerCell.y + y,
                    centerCell.z
                );

                OccupancyManager.Instance.SetOccupiedForMovement(c, built);
            }
        }
    }
}


