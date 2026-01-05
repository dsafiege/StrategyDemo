using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIObjectPool : MonoBehaviour
{
    public GameObject buttonPrefab;
    public int poolSize = 16;  // number of visible slots

    public readonly List<GameObject> pooledButtons = new();

    public Transform contentParent;

    void Awake()
    {
        BuildPool();
    }

    void BuildPool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            var obj = Instantiate(buttonPrefab, contentParent);
            obj.SetActive(true);
            pooledButtons.Add(obj);
        }
    }
}
