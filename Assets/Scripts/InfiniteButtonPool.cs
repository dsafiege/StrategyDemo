using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InfiniteButtonPool : MonoBehaviour
{
    [Header("Your REAL authored buttons")]
    public List<GameObject> sourceButtons;   

    [Header("Number of visible UI button instances")]
    public int visibleSlotCount = 16;

    [Header("Grid columns (buttons per row)")]
    public int rowSize = 2;

    public ScrollRect scrollRect;
    public Transform contentParent;

    private readonly List<GameObject> pooledButtons = new();
    private int logicalStartIndex = 0;

    void Start()
    {
        BuildPool();
        scrollRect.onValueChanged.AddListener(OnScroll);
        RefreshOrder();
    }

    void BuildPool()
    {
        int count = sourceButtons.Count;

        for (int i = 0; i < visibleSlotCount; i++)
        {
            int srcIndex = i % count;

            // instantiate the original button prefab
            var btn = Instantiate(sourceButtons[srcIndex], contentParent);
            btn.SetActive(true);

            pooledButtons.Add(btn);
        }
    }

    void OnScroll(Vector2 pos)
    {
        if (pos.y <= 0.01f)
        {
            logicalStartIndex = (logicalStartIndex + rowSize) % sourceButtons.Count;
            ShiftForwardRow();
            scrollRect.verticalNormalizedPosition = 0.5f;
        }

        if (pos.y >= 0.99f)
        {
            logicalStartIndex -= rowSize;
            if (logicalStartIndex < 0)
                logicalStartIndex += sourceButtons.Count;

            ShiftBackwardRow();
            scrollRect.verticalNormalizedPosition = 0.5f;
        }
    }

    void ShiftForwardRow()
    {
        for (int i = 0; i < rowSize; i++)
        {
            var first = pooledButtons[0];
            pooledButtons.RemoveAt(0);
            pooledButtons.Add(first);

            first.transform.SetAsLastSibling();
        }

        RefreshOrder();
    }

    void ShiftBackwardRow()
    {
        for (int i = 0; i < rowSize; i++)
        {
            var last = pooledButtons[^1];
            pooledButtons.RemoveAt(pooledButtons.Count - 1);
            pooledButtons.Insert(0, last);

            last.transform.SetAsFirstSibling();
        }

        StartCoroutine(RefreshNextFrame());
    }

    System.Collections.IEnumerator RefreshNextFrame()
    {
        // let GridLayoutGroup finish layout first
        yield return null;

        RefreshOrder();
    }


    void RefreshOrder()
    {
        int count = sourceButtons.Count;

        for (int i = 0; i < pooledButtons.Count; i++)
        {
            int srcIndex = (logicalStartIndex + i) % count;

            pooledButtons[i].name = sourceButtons[srcIndex].name;
        }
    }
}
