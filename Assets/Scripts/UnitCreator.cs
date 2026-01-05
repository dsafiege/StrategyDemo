using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UnitCreator : MonoBehaviour
{
    [Header("Panels")]
    public GameObject soldierPanel;
    public GameObject crusaderPanel;
    public GameObject wizardPanel;

    [Header("Create Button + Building + Data")]
    public Button createUnitButton;
    public Button createButton;
    public GameObject buildingPrefab;
    public BuildingData customData;

    const int MAX_TOTAL = 8;

    PanelCounter soldier;
    PanelCounter crusader;
    PanelCounter wizard;

    void Awake()
    {
        ToggleMenu(false);
        soldier = InitPanel(soldierPanel);
        crusader = InitPanel(crusaderPanel);
        wizard = InitPanel(wizardPanel);

        createButton.onClick.AddListener(OnCreateClicked);
        createUnitButton.onClick.AddListener(OnCreateUnitClicked);

        UpdateUIState();
    }

    PanelCounter InitPanel(GameObject panelRoot)
    {
        var p = new PanelCounter();

        p.root = panelRoot;

        p.up = FindChildByTag<Button>(panelRoot, "up");
        p.down = FindChildByTag<Button>(panelRoot, "down");
        p.countText = FindChildByTag<TMP_Text>(panelRoot, "counter");

        p.count = 0;
        p.countText.text = "0";

        p.up.onClick.AddListener(() => OnIncrease(p));
        p.down.onClick.AddListener(() => OnDecrease(p));

        return p;
    }

    T FindChildByTag<T>(GameObject root, string tag) where T : Component
    {
        foreach (var c in root.GetComponentsInChildren<Transform>(true))
            if (c.CompareTag(tag))
                return c.GetComponent<T>();

        Debug.LogError($"Tag '{tag}' not found under {root.name}");
        return null;
    }

    void OnIncrease(PanelCounter panel)
    {
        AudioManager.Instance.PlaySFX("Click");

        if (GetTotal() >= MAX_TOTAL)
            return;

        panel.count++;
        panel.countText.text = panel.count.ToString();

        UpdateUIState();
    }

    void OnDecrease(PanelCounter panel)
    {
        AudioManager.Instance.PlaySFX("Click");

        if (panel.count <= 0)
            return;

        panel.count--;
        panel.countText.text = panel.count.ToString();

        UpdateUIState();
    }

    int GetTotal() =>
        soldier.count + crusader.count + wizard.count;

    // ----- button enable / disable rules -----

    void UpdateUIState()
    {
        int total = GetTotal();

        // down buttons disabled at 0
        SetButtonState(soldier.down, soldier.count > 0);
        SetButtonState(crusader.down, crusader.count > 0);
        SetButtonState(wizard.down, wizard.count > 0);

        // up disabled when total == MAX
        bool canIncrease = total < MAX_TOTAL;

        SetButtonState(soldier.up, canIncrease);
        SetButtonState(crusader.up, canIncrease);
        SetButtonState(wizard.up, canIncrease);

        // create button only enabled at exact total
        bool canCreate = total == MAX_TOTAL;

        SetButtonState(createButton, canCreate);
    }

    void SetButtonState(Button btn, bool enabled)
    {
        btn.interactable = enabled;

        // optional grey-out effect
        var cg = btn.GetComponent<CanvasGroup>();
        if (cg != null)
            cg.alpha = enabled ? 1f : 0.5f;
    }

    // ----- create button -----

    void OnCreateClicked()
    {
        if (!createButton.interactable)
            return;

        var data = customData;

        if (data == null)
        {
            Debug.LogError("Building prefab has no BuildingData component");
            return;
        }
        
        // add units based on counters
        for (int i = 0; i < soldier.count; i++)
            data.soldiers[i] = SoldierType.defaultSoldier;

        for (int i = 0; i < crusader.count; i++)
            data.soldiers[soldier.count + i] = SoldierType.eliteSoldier;

        for (int i = 0; i < wizard.count; i++)
            data.soldiers[soldier.count + crusader.count + i] = SoldierType.wizardSoldier;

        // start placement

        PlacementController pc = FindObjectOfType<PlacementController>();
        pc.StartPlacement(data, buildingPrefab);

        InfoPanelController.Instance.AssignInfo(data);
        AudioManager.Instance.PlaySFX("Click");

        ToggleMenu(false);
    }

    void OnCreateUnitClicked()
    {
        ToggleMenu(true);
        AudioManager.Instance.PlaySFX("Click");
    }

    void ToggleMenu(bool visible)
    {
        createUnitButton.gameObject.SetActive(!visible);
        soldierPanel.SetActive(visible);
        crusaderPanel.SetActive(visible);
        wizardPanel.SetActive(visible);
        createButton.gameObject.SetActive(visible);
    }

    class PanelCounter
    {
        public GameObject root;
        public Button up;
        public Button down;
        public TMP_Text countText;
        public int count;
    }
}
