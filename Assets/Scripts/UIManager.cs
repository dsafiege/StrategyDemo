using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;
    public Transform worldCanvas;

    void Awake()
    {
        Instance = this;
    }
}

