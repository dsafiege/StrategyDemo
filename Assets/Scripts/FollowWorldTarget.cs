using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FollowWorldTarget : MonoBehaviour
{
    public Transform target;
    public Vector3 offset;
    public bool isMoving = true;
    bool positionedOnce = false;

    void LateUpdate()
    {
        if (!target) return;

        if (!isMoving && positionedOnce)
            return;

        Vector3 p = target.position + offset;

        float pixelsPerUnit = 16f;
        p.x = Mathf.Round(p.x * pixelsPerUnit) / pixelsPerUnit;
        p.y = Mathf.Round(p.y * pixelsPerUnit) / pixelsPerUnit;

        transform.position = p;

        positionedOnce = true;
    }
}

