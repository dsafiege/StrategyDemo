using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class PathHelpers
{
    // by this, we convert the list of local paths to world points by TransformPoint
    public static List<Vector3> LocalOffsetsToWorld(Transform center, List<Vector3> localPaths)
    {
        List<Vector3> world = new List<Vector3>(localPaths.Count);
        foreach (var off in localPaths)
            world.Add(center.TransformPoint(off)); // assumes z=0 in local space
        return world;
    }
}

