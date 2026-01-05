using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class AStarPathFinder : MonoBehaviour
{
    public Tilemap groundTileMap;
    int currentRequestId = 0;

    List<Vector3Int> open;
    HashSet<Vector3Int> closed;

    Dictionary<Vector3Int, Vector3Int> cameFrom;
    Dictionary<Vector3Int, int> gScore;

    Vector3Int start;
    Vector3Int end;

    bool isFinding;
    int requestId;
    int safety;

    public List<Vector3> resultPath { get; private set; }

    public bool HasResult => !isFinding && resultPath != null;

    public Vector3 finalDestination;

    public void ClearResult()
    {
        resultPath = null;
    }

    void Update()
    {
        if (!isFinding)
            return;

        const int STEPS_PER_FRAME = 50;

        for (int i = 0; i < STEPS_PER_FRAME; i++)
        {
            if (StepFindPath())
            {
                isFinding = false;
                // path is now in resultPath
                return;
            }
        }
    }


    // assign the tilemap to this in the constructor
    /*public AStarPathFinder(Tilemap groundTileMap)
    {
        ground = groundTileMap;
    }*/

    public void FindPath(Vector3 startWorld, Vector3 endWorld)
    {
        // turn start and end location to cell format
        start = groundTileMap.WorldToCell(startWorld);
        end = groundTileMap.WorldToCell(endWorld);

        var endCell = groundTileMap.WorldToCell(endWorld);

        if (!groundTileMap.HasTile(endCell))
        {
            Debug.LogWarning("End cell is invalid, aborting path");
            resultPath = new List<Vector3>();
            return;
        }

        // contains cells that are discovered but yet to be processed (begins with the start cell)
        open = new List<Vector3Int> { start };

        closed = new HashSet<Vector3Int>();

        // key = current cell, value = previous cell "how did i get here"
        cameFrom = new Dictionary<Vector3Int, Vector3Int>();

        // the start cell costs 0 the reach (others are infinite for now)
        gScore = new Dictionary<Vector3Int, int> { [start] = 0 };

        currentRequestId++;
        requestId = currentRequestId;
        safety = 0;
        isFinding = true;
        resultPath = null;
    }

    bool StepFindPath()
    {
        // if there are no more nodes, there's no path
        if (open.Count == 0)
        {
            resultPath = new List<Vector3>();
            return true;
        }

        // cancellaion
        if (requestId != currentRequestId)
        {
            resultPath = new List<Vector3>();
            return true;
        }

        // safety
        safety++;
        if (safety > 10000)
        {
            Debug.LogError("A* aborted: infinite loop");
            resultPath = new List<Vector3>();
            return true;
        }

        // heuristics
        Vector3Int current = open[0];
        int bestF = gScore[current] + Heuristic(current, end);

        foreach (var cell in open)
        {
            int f = gScore[cell] + Heuristic(cell, end);
            if (f < bestF)
            {
                bestF = f;
                current = cell;
            }
        }

        // endd
        if (current == end)
        {
            finalDestination = current;
            resultPath = ReconstructPath(cameFrom, current);
            return true;
        }

        // remove the current cell to not check it again
        open.Remove(current);
        closed.Add(current);

        // a*
        foreach (var neighbor in GetNeighbors(current))
        {
            if (closed.Contains(neighbor))
                continue;

            if (OccupancyManager.Instance.IsOccupiedForMovement(neighbor))
                continue;

            int tentative = gScore[current] + 1;

            //tentative: cost of a newly discovered path to neighbor
            //gScore[neighbor]: best known cost so far to reach the current neighbor

            //if greatestScore is empty for this neighbor, OR the new path is cheaper than prev gScore
            if (!gScore.ContainsKey(neighbor) || tentative < gScore[neighbor])
            {
                cameFrom[neighbor] = current;
                gScore[neighbor] = tentative;

                if (!open.Contains(neighbor))
                    open.Add(neighbor);
            }
        }
        return false;
    }

    List<Vector3> ReconstructPath(Dictionary<Vector3Int,Vector3Int> map, Vector3Int current)
    {
        var path = new List<Vector3>();

        while (map.ContainsKey(current))
        {
            //constructing the chosen path from cameFrom
            path.Add(groundTileMap.GetCellCenterWorld(current));
            current = map[current]; //signs the previous key from current
        }

        path.Reverse(); //so it will start from the beginning
        return path;
    }

    IEnumerable<Vector3Int> GetNeighbors(Vector3Int c)
    {
        Vector3Int[] dirs = {
        Vector3Int.up,
        Vector3Int.down,
        Vector3Int.left,
        Vector3Int.right
        };

        foreach (var d in dirs)
        {
            var n = c + d;

            // ignore cells that don't exist on the tilemap
            if (!groundTileMap.HasTile(n))
                continue;

            yield return n;
        }
    }

    int Heuristic(Vector3Int a, Vector3Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    public void ForceReset()
    {
        StopAllCoroutines();
        isFinding = false;
        resultPath = null;
        safety = 0;
        open?.Clear();
    }

}
