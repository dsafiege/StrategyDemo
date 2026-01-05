using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;

public interface ISelectable
{
    void OnHover();
    void OnHoverExit();
    void OnSelect();
    void OnDeselect();
}

public class Building : MonoBehaviour, ISelectable, IDamageable, IHealable
{
    [Header("Data")]
    public BuildingData data;

    [Header("View References")]
    public GameObject buildingSprite;
    public GameObject healthBarPrefab;

    [Header("Runtime")]
    private BuildingController controller;
    private HealthBar healthBar;

    private Highlightable highlight;
    private SpriteRenderer[] renderers;
    private List<Color> originalColors = new();

    private bool isSelected;
    private bool isPreview;

    private GameObject ui;

    // events (view level)
    public event Action<bool> HoverChanged;
    public event Action<bool> SelectionChanged;
    public event Action Destroyed;

    protected virtual void Awake()
    {
        controller = new BuildingController(data);

        controller.Damaged += OnDamaged;
        controller.Healed += OnHealed;
        controller.Destroyed += OnDestroyed;

        isPreview = transform.parent != null && transform.parent.CompareTag("preview");

        renderers = GetComponentsInChildren<SpriteRenderer>();
        foreach (var r in renderers)
            originalColors.Add(r.color);

        highlight = GetComponent<Highlightable>();

        InitHealthBar();
    }

    private void InitHealthBar()
    {
        if (healthBarPrefab == null) return;

        Transform canvas = UIManager.Instance.worldCanvas;
        ui = Instantiate(healthBarPrefab, canvas);

        healthBar = ui.GetComponent<HealthBar>();
        healthBar.SetMaxHealth(controller.State.MaxHP);

        ui.GetComponent<FollowWorldTarget>().target = transform;
        ui.SetActive(false);
    }

    //  DAMAGE / HEAL INPUT
    public void TakeDamage(int dmg)
    {
        controller.Damage(dmg);
    }

    public void Heal(int amount)
    {
        controller.Heal(amount);
    }

    // IDAMAGEABLE
    public int GetHP()
    {
        return controller.GetHP();
    }

    public Transform GetTransform()
    {
        return transform;
    }

    //IHEALABLE
    public int GetMaxHP()
    {
        return controller.GetMaxHP();
    }

    public void SetBar(bool active)
    {
        ui.SetActive(active);
    }

    public List<Color> GetOriginalColors()
    {
        return originalColors;
    }

    public SpriteRenderer[] GetSpriteRenderers()
    {
        return renderers;
    }

    public bool IsSelected()
    {
        return isSelected;
    }

    public bool GetIsPreview()
    {
        return isPreview;
    }

    public Color GetSelectedColor()
    {

        foreach (Transform child in transform)
        {
            if (child.CompareTag("building"))
                return child.GetComponent<SpriteRenderer>().color;
        }

        return Color.white;
    }

    //  CONTROLLER CALLBACKS
    private void OnDamaged()
    {
        ui.SetActive(true);
        healthBar.SetHealth(controller.State.HP);
    }

    private void OnHealed()
    {
        ui.SetActive(true);
        healthBar.SetHealth(controller.State.HP);
    }

    private void OnDestroyed()
    {
        Destroyed = null;
        SelectionManager.Instance?.ClearSelection(this);
        StartCoroutine(FadeAndDestroy());
    }

    //  SELECTION (VIEW)
    public virtual void OnHover()
    {
        if (isPreview) return;
        HoverChanged?.Invoke(true);
        highlight.SetHover(true);
    }

    public virtual void OnHoverExit()
    {
        if (isPreview) return;
        HoverChanged?.Invoke(false);
        highlight.SetHover(false);
    }

    public virtual void OnSelect()
    {
        if (isPreview) return;

        isSelected = true;
        SelectionChanged?.Invoke(true);

        if (ui != null) ui.SetActive(true);

        highlight.SetSelected(true);
    }

    public virtual void OnDeselect()
    {
        if (isPreview) return;

        isSelected = false;
        SelectionChanged?.Invoke(false);

        if (ui != null) ui.SetActive(false);

        //InfoPanelController.Instance.SetInfo(false);
        highlight.SetSelected(false);
    }

    //  DESTROY VISUAL
    private IEnumerator FadeAndDestroy()
    {
        GetComponent<Collider2D>().enabled = false;

        float duration = 0.5f;
        float t = 0;

        var uiImgs = ui.GetComponentsInChildren<Image>();

        while (t < duration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(1f, 0f, t / duration);

            foreach (var r in renderers)
            {
                if (r == null) continue;
                var c = r.color; c.a = a; r.color = c;
            }

            foreach (var u in uiImgs)
            {
                if (u == null) continue;
                var c = u.color; c.a = a; u.color = c;
            }

            yield return null;
        }

        // cleanup belongs to services not view
        OccupancyManager.Instance.RemoveOccupied(gameObject);
        OccupancyManager.Instance.RemoveOccupiedMovement(gameObject);

        Destroy(ui);
        Destroy(gameObject);
    }
}

public class BuildingState
{
    public int HP { get; private set; }
    public int MaxHP { get; }

    public bool IsDestroyed => HP <= 0;

    public BuildingState(int hp)
    {
        HP = hp;
        MaxHP = hp;
    }

    public void TakeDamage(int amount)
    {
        HP = Math.Max(0, HP - amount);
    }

    public void Heal(int amount)
    {
        HP = Math.Min(MaxHP, HP + amount);
    }
}

public class BuildingController
{
    public BuildingState State { get; }

    public event Action Damaged;
    public event Action Healed;
    public event Action Destroyed;

    public BuildingController(BuildingData data)
    {
        State = new BuildingState(data.hp);
    }

    public void Damage(int dmg)
    {
        if (State.IsDestroyed) return;

        State.TakeDamage(dmg);
        Damaged?.Invoke();

        if (State.IsDestroyed)
            Destroyed?.Invoke();
    }

    public void Heal(int heal)
    {
        if (State.IsDestroyed) return;

        State.Heal(heal);
        Healed?.Invoke();
    }

    public int GetHP()
    {
        return State.HP;
    }

    public int GetMaxHP()
    {
        return State.MaxHP;
    }
}

/////////////// BEFORE MVC ////////////////////////////
/*public class Building : MonoBehaviour, ISelectable, IDamageable, IHealable
{
    public event Action<bool> HoverChanged;
    public event Action<bool> SelectionChanged;
    public event Action Destroyed;


    protected bool isHovered;
    protected bool isSelected;

    public BuildingData data;
    public GameObject healthBarPrefab;

    private Highlightable highlight;
    public GameObject buildingSprite;
    private int hp;
    private int maxHp;

    private SpriteRenderer sr;
    private bool isPreview = false;
    private GameObject ui;

    List<Color> originals = new();
    SpriteRenderer[] renderers;

    protected virtual void Awake()
    {
        if (IsPreview("preview")) isPreview = true;
        //if (this.GetIsPreview()) this.GetComponent<SpriteRenderer>().sortingLayerName = "preview";

        //ApplySize();
        //data.buildingSize += data.offset;
        sr = buildingSprite.GetComponent<SpriteRenderer>();
        if (data != null)
        {
            hp = data.hp;
            Transform worldCanvas = UIManager.Instance.worldCanvas;
            ui = Instantiate(healthBarPrefab, worldCanvas);

            ui.GetComponent<HealthBar>().SetMaxHealth(hp);
            maxHp = hp;

            ui.GetComponent<FollowWorldTarget>().target = transform;
            ui.SetActive(false);
            if (data.previewSprite != null) sr.sprite = data.previewSprite; // set sprite from data
        }

        renderers = GetComponentsInChildren<SpriteRenderer>();

        for (int i = 0; i < renderers.Length; i++)
            originals.Add(renderers[i].color);

        highlight = gameObject.GetComponent<Highlightable>();
        HoverChanged += OnHoverVisual;
        SelectionChanged += OnSelectionVisual;
    }
    bool IsPreview(string parentTag)
    {
        Transform current = this.transform.parent;

        while (current != null)
        {
            if (current.CompareTag(parentTag))
                return true;

            //current = current.parent;
        }

        return false;
    }


    /*void ApplySize()
    {
        Vector3 newScale = new Vector3(data.size.x, data.size.y, 1);
        buildingSprite.transform.localScale = newScale;
    }*/

/*public void TakeDamage(int dmg)
{
    if (ui == null) return;
    ui.SetActive(true);
    hp -= dmg;
    ui.GetComponent<HealthBar>().SetHealth(hp);
    if (hp <= 0) DestroyBuilding();
}

public void Heal(int heal)
{
    if (ui == null) return;
    ui.SetActive(true);
    hp += heal;
    ui.GetComponent<HealthBar>().SetHealth(hp);
}

public Transform GetTransform()
{
    return transform;
}

public int GetHP()
{
    return hp;
}

public int GetMaxHP()
{
    return maxHp;
}

public void SetBar(bool active)
{
    ui.SetActive(active);
}

public List<Color> GetOriginalColors()
{
    return originals;
}

public SpriteRenderer[] GetSpriteRenderers()
{
    return renderers;
}

public Color GetSelectedColor()
{

    foreach (Transform child in transform)
    {
        if (child.CompareTag("building"))
            return child.GetComponent<SpriteRenderer>().color;
    }

    return Color.white;
}

public bool IsSelected()
{
    return isSelected;
}

void DestroyBuilding()
{

    //Destroyed?.Invoke();
    StartCoroutine(FadeAndDestroy());
}

void OnDestroy()
{
    Destroyed = null;
}

IEnumerator FadeAndDestroy()
{
    HoverChanged -= OnHoverVisual;
    SelectionChanged -= OnSelectionVisual;
    GetComponent<Collider2D>().enabled = false;

    SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
    Image[] uiRenderers = ui.GetComponentsInChildren<Image>();

    float duration = 0.5f;
    float elapsed = 0f;

    while (elapsed < duration)
    {
        elapsed += Time.deltaTime;
        float alpha = Mathf.Lerp(1f, 0f, elapsed / duration);

        foreach (var sr in renderers)
        {
            if (sr == null) break;

            var c = sr.color;
            c.a = alpha;
            sr.color = c;
        }

        foreach (var ur in uiRenderers)
        {
            if (ur == null) break;

            var c = ur.color;
            c.a = alpha;
            ur.color = c;
        }

        if (Math.Abs(elapsed - duration) < 0.05f)
            break;

        yield return null;
    }
    OccupancyManager.Instance.RemoveOccupied(gameObject);
    OccupancyManager.Instance.RemoveOccupiedMovement(gameObject);
    Destroy(gameObject);
    Destroy(ui);
}

public void SetAsPreview(bool p)
{
    isPreview = p;
}

public bool GetIsPreview()
{
    return isPreview;
}

// ISelectable
public virtual void OnHover()
{
    if (this.GetIsPreview()) return;

    HoverChanged?.Invoke(true);
    //highlight.SetHover(true);
}

public virtual void OnHoverExit()
{
    if (this.GetIsPreview()) return;

    HoverChanged?.Invoke(false);
    //highlight.SetHover(false);
}

public virtual void OnSelect()
{
    if (this.GetIsPreview()) return;

    //AudioManager.Instance.PlaySFX("Click");
    isSelected = true;
    SelectionChanged?.Invoke(true);
    InfoPanelController.Instance.AssignInfo(data);
    //highlight.SetSelected(true);
}

public virtual void OnDeselect()
{   
    if (this.GetIsPreview()) return;

    isSelected = false;
    SelectionChanged?.Invoke(false);
    InfoPanelController.Instance.SetInfo(false);
    //highlight.SetSelected(false);
}

// BUILDING VISUALS (VIEW)
void OnHoverVisual(bool hovered)
{
    if (isSelected) return; // selection overrides hover

    highlight.SetHover(hovered);
}

void OnSelectionVisual(bool selected)
{
    if (hp < data.hp) ui.SetActive(true);
    else ui.SetActive(selected);

    highlight.SetSelected(selected);
}
}*/