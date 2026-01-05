using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Highlightable : MonoBehaviour
{
    public Color hoverColor = Color.yellow;
    public Color selectedColor = Color.cyan;

    enum State
    {
        None,
        Hovered,
        Selected
    }

    State state = State.None;
    SpriteRenderer[] renderers;
    Color[] originalColors;

    void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>();

        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            originalColors[i] = renderers[i].color;
    }

    // hover
    public void SetHover(bool on)
    {
        if (state == State.Selected) return;

        state = on ? State.Hovered : State.None;
        UpdateVisual();
    }

    // selection
    public void SetSelected(bool on)
    {
        state = on ? State.Selected : State.None;
        UpdateVisual();
    }

    // visual update
    void UpdateVisual()
    {
        switch (state)
        {
            case State.Hovered:
                ApplyColor(hoverColor);
                break;

            case State.Selected:
                ApplyColor(selectedColor);
                break;

            case State.None:
                RestoreOriginal();
                break;
        }
    }

    void ApplyColor(Color c)
    {
        if (gameObject != null)
            foreach (var r in renderers)
                r.color = c;
    }

    void RestoreOriginal()
    {
        if (gameObject != null)
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].color = originalColors[i];
    }
}


