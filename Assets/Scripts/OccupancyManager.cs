using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class OccupancyManager : MonoBehaviour
{
    public static OccupancyManager Instance;
    public Tilemap groundTileMap;
    private Dictionary<Vector3Int, GameObject> occupied = new Dictionary<Vector3Int, GameObject>();
    private Dictionary<Vector3Int, GameObject> occupiedForMovement = new Dictionary<Vector3Int, GameObject>();

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public bool IsOccupied(Vector3Int cell) => occupied.ContainsKey(cell);

    public bool IsOccupiedForMovement(Vector3Int cell) => occupiedForMovement.ContainsKey(cell);

    public void SetOccupied(Vector3Int cell, GameObject go)
    {
        occupied[cell] = go;
    }

    public void SetOccupiedForMovement(Vector3Int cell, GameObject go)
    {
        occupiedForMovement[cell] = go;
    }

    public void ClearOccupied(Vector3Int cell)
    {
        if (occupied.ContainsKey(cell)) occupied.Remove(cell);
    }

    public void ClearOccupiedForMovement(Vector3Int cell)
    {
        if (occupiedForMovement.ContainsKey(cell)) occupiedForMovement.Remove(cell);
    }

    public GameObject GetOccupier(Vector3Int cell)
    {
        occupied.TryGetValue(cell, out var g); return g;
    }

    public void RemoveOccupied(GameObject go)
    {
        List<Vector3Int> keysToRemove = new List<Vector3Int>();

        foreach (var kvp in occupied)
        {
            if (kvp.Value == go)
            {
                keysToRemove.Add(kvp.Key);
            }
        }

        if (keysToRemove.Count > 0)
        {
            for (int i = 0; i < keysToRemove.Count; ++i)
            {
                ClearOccupied(keysToRemove[i]);
            }
        }
    }

    public void RemoveOccupiedMovement(GameObject go)
    {
        List<Vector3Int> keysToRemove = new List<Vector3Int>();

        foreach (var kvp in occupiedForMovement)
        {
            if (kvp.Value == go)
            {
                keysToRemove.Add(kvp.Key);
            }
        }

        if (keysToRemove.Count > 0)
        {
            for (int i = 0; i < keysToRemove.Count; ++i)
            {
                ClearOccupiedForMovement(keysToRemove[i]);
            }
        }
    }
}