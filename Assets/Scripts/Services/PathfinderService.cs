using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class PathfinderService : MonoBehaviour
{
    public static PathfinderService Instance;

    public Tilemap groundTilemap;

    public AStarPathFinder pathfinder;

    //List<Soldier> pendingSoldiers;

    List<Soldier> pendingSoldiers;

    Vector3 finalDestination;


    void Awake()
    {
        Debug.Log("PathfinderService Awake");
        if (Instance != null) Destroy(gameObject);
        Instance = this;

        if (groundTilemap == null)
            Debug.LogError("groundTilemap is NULL");

    }

    void Update()
    {
        if (!pathfinder.HasResult || pendingSoldiers == null)
            return;
        if (pathfinder.resultPath.Count < 1) 
            return;

        int count = 0;

        // for end of the path
        float spacing = 0.6f; // desired distance between soldiers
        float circumference = pendingSoldiers.Count * spacing;
        float circleRadius = Mathf.Max(circumference / (2f * Mathf.PI), 0.8f);
        finalDestination = pathfinder.resultPath[pathfinder.resultPath.Count - 1];

        foreach (var s in pendingSoldiers)
        {
            //----- OFFSET CALCULATION --------- (TO BE USED IN PROCESSPATH)//
            float offsetRadius = 0.5f;
            float angle = count * Mathf.PI * 2f / pendingSoldiers.Count;

            s.formationOffset = new Vector2( 
                Mathf.Cos(angle),
                Mathf.Sin(angle)
            ) * offsetRadius;

            //------ FORMATION INDEX (TO BE USED IN PROCESSPATH) --------- //
            s.formationIndex = count;

            //------ SET FORMATION TARGET FOR EACH SOLDIER ----------- //
            Vector3 ideal = finalDestination + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * circleRadius;
            Vector3Int cell = groundTilemap.WorldToCell(ideal);
            s.SetFormationTarget(cell,angle,circleRadius,ideal);

            // -------!!!!! FOLLOW PATH !!!!!!---------- //
            s.FollowPath(pathfinder.resultPath);
            count++;
        }

        pathfinder.ClearResult();
        pendingSoldiers = null;
    }

    /*public List<Vector3> FindPathForUnits(Vector3 start, Vector3 destination)
    {
        // caller provides start pos per soldier if needed later
        return pathfinder.FindPath(start, destination);
    }*/

    public void FindPathForUnits(
        Vector3 start,
        Vector3 destination,
        List<Soldier> soldiers
    )
    {
        pathfinder.ForceReset();
        pendingSoldiers = soldiers;
        pathfinder.FindPath(start, destination); //since it's single-frame, sharing pendingSoldiers for all barracks is fine.
    }

    public bool IsPendingSoldiers() {
        if (pendingSoldiers != null) return true;
        return false;
    }

}

