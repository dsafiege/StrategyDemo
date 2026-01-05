using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public interface IHealable
{
    void Heal(int amount);
    int GetHP();
    int GetMaxHP();
    void SetBar(bool active);
    List<Color> GetOriginalColors();
    SpriteRenderer[] GetSpriteRenderers();
    Transform GetTransform();
    Color GetSelectedColor();
    bool IsSelected();
}

public class HealerBuilding : Building
{
    [Header("Healing Settings")]
    [SerializeField] float rangeRadius = 2.5f;
    [SerializeField] int healAmount = 3;
    [SerializeField] float healInterval = 1.25f;

    [Tooltip("If true, the healer can also heal itself")]
    [SerializeField] bool canHealSelf = true;

    [Header("Visual Feedback")]
    [SerializeField] Color healColor = Color.green;
    [SerializeField] float flashDuration = 0.15f;
    [SerializeField] int flashCount = 2;

    Coroutine healRoutine;
    Dictionary<IHealable, Coroutine> flashRoutines = new();

    public SpriteRenderer rangeCircle;
    public bool attackerHealer = false;

    private void OnDestroy()
    {
        if (healRoutine != null)
            StopCoroutine(healRoutine);
    }

    void Start()
    {
        if (this.GetIsPreview())
            rangeCircle.enabled = true;

        else if (rangeCircle != null)
            rangeCircle.enabled = false;

        UpdateRangeCircleScale();

        if (!this.GetIsPreview())
        {
            healRoutine = StartCoroutine(HealLoop());
        }
    }

    void UpdateRangeCircleScale()
    {
        if (rangeCircle != null)
            rangeCircle.transform.localScale = Vector3.one * (rangeRadius * 0.011f);
    }

    public override void OnSelect()
    {
        base.OnSelect();
        if (rangeCircle != null)
            rangeCircle.enabled = true;
    }

    public override void OnDeselect()
    {
        base.OnDeselect();
        if (rangeCircle != null)
            rangeCircle.enabled = false;
    }

    IEnumerator HealLoop()
    {
        AudioManager.Instance.PlaySFX("Heal");
        var wait = new WaitForSeconds(healInterval);

        while (this && gameObject)
        {
            var targets = GetHealTargets();
            print(targets.Count);

            if (targets == null || targets.Count == 0)
            {
                yield return wait;
                continue;
            }

            // heal every target at once
            foreach (var t in targets)
            {
                if (t == null)
                    continue;

                var c = t as Component;
                if (!c || !c.transform)
                    continue;

                if (Vector2.Distance(transform.position, c.transform.position) > rangeRadius)
                    continue;

                t.SetBar(true);

                // heal NOW (same frame)
                if (t.GetHP() >= t.GetMaxHP())
                {
                    t.Heal(0);
                    print(t.GetHP() + " and " + t.GetMaxHP() + "i healed nun!");
                }
                    
                else if (t.GetHP() + healAmount >= t.GetMaxHP())
                {
                    t.Heal(t.GetMaxHP() - t.GetHP());
                    print("i healed a bit!");
                }
                    
                else
                {
                    t.Heal(healAmount);
                    print("i healed all!");
                }

                StartHealFlash(t);
            }

            yield return wait;
        }
    }

    List<IHealable> GetHealTargets()
    {

        return Physics2D.OverlapCircleAll(transform.position, rangeRadius)
            .Select(h => h.GetComponentInParent<IHealable>())
            .Where(d =>
                d != null &&
                (ReferenceEquals(d, this)
                    ? canHealSelf
                    : ((d is AttackerBuilding) == attackerHealer))
            )
            .OrderBy(d =>
                Vector2.Distance(transform.position, d.GetTransform().position)
            )
            .ToList();
    }

    void StartHealFlash(IHealable t)
    {
        if (flashRoutines.TryGetValue(t, out var routine) && routine != null)
            StopCoroutine(routine);

        var newRoutine = StartCoroutine(FlashHealEffect(t));

        flashRoutines[t] = newRoutine;
    }

    IEnumerator FlashHealEffect(IHealable t)
    {
        Transform coloredChild = null;
        if (t is Building) coloredChild = FindChildWithTag(t.GetTransform(), "building");
        SpriteRenderer[] renderers = t.GetSpriteRenderers();
        List<Color> originals = t.GetOriginalColors();
        Color selectedColor = t.GetSelectedColor();
        
        for (int i = 0; i < flashCount; i++)
        {
            if (coloredChild != null) 
                coloredChild.GetComponent<SpriteRenderer>().color = healColor;
            else
            {
                foreach (var sr in renderers)
                    sr.color = healColor;
            }

            yield return new WaitForSeconds(flashDuration);

            
            for (int j = 0; j < renderers.Length; j++)
            {
                if (!(t.IsSelected()))
                    renderers[j].color = originals[j];
                else
                    renderers[j].color = selectedColor;
            }
                

            yield return new WaitForSeconds(flashDuration);
        }
    }

    Transform FindChildWithTag(Transform parent, string tag)
    {
        foreach (Transform child in parent)
        {
            if (child.CompareTag(tag))
                return child;
        }

        return null;
    }



    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, rangeRadius);
    }
}

