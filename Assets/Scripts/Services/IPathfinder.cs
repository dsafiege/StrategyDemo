using System.Collections.Generic;
using UnityEngine;

public interface IPathfinder
{
    void FindPath(Vector3 startWorld, Vector3 endWorld);
}

