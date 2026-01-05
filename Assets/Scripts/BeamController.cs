using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class BeamController : MonoBehaviour
{
    GameObject beamObject;
    List<Animator> icicleAnimators = new();
    List<Transform> icicleTransforms = new();

    bool multiple;
    float rangeRadius;
    int damage;
    float animationOffset;
    float fireDelay;

    Coroutine attackLoop;
    List<IDamageable> targets;

    List<SpriteRenderer> visuals = new();

    void Awake()
    {
        if (multiple)
        {
            foreach (Transform child in this.gameObject.transform)
            {
                visuals.Add(child.GetComponent<SpriteRenderer>());
            }
        }
        else visuals.Add(this.gameObject.GetComponent<SpriteRenderer>());

        SetVisualsVisible(false);

        beamObject = this.gameObject;
        icicleAnimators.Clear();
        icicleTransforms.Clear();

        foreach (Transform child in beamObject.transform)
        {
            var anim = child.GetComponent<Animator>();
            if (anim != null)
            {
                icicleAnimators.Add(anim);
                icicleTransforms.Add(child);
            }
        }

        Debug.Log("Icicle count = " + icicleAnimators.Count);
    }

    private void OnDestroy()
    {
        if (attackLoop != null)
            StopCoroutine(attackLoop);
    }


    void Start()
    {
        StartCoroutine(AttackLoopWithDesync());
    }

    IEnumerator AttackLoopWithDesync()
    {
        // slight desync so rain doesn't look robotic
        yield return new WaitForSeconds(Random.Range(1.8f, 2.4f));

        yield return AttackLoop(); // your existing loop
    }


    public void StartAttack()
    {
        if (attackLoop != null)
            StopCoroutine(attackLoop);

        attackLoop = StartCoroutine(AttackLoop());
    }

    public void StopAttack()
    {
        if (attackLoop != null)
            StopCoroutine(attackLoop);

        attackLoop = null;
    }

    public void AssignBeam(bool multiple, float rangeRadius, int damage, float animationOffset, float fireDelay)
    {
        this.multiple = multiple;
        this.rangeRadius = rangeRadius;
        this.damage = damage;
        this.animationOffset = animationOffset;
        this.fireDelay = fireDelay;
    }

    IEnumerator AttackLoop()
    {
        if (multiple) yield return new WaitForSeconds(Random.Range(0.25f, 1.2f));

        var waitBetweenTargets = new WaitForSeconds(0.5f);
        var waitWhenNoTargets = new WaitForSeconds(0.25f);

        SetVisualsVisible(true);

        while (this && gameObject)
        {
            var targets = CalculateTargets();

            if (targets == null || targets.Count == 0)
            {
                SetVisualsVisible(false);
                yield return waitWhenNoTargets;
                continue;
            }

            foreach (var t in targets)
            {
                if (t == null)
                    continue;

                // validate unity object before calling interface methods
                var c = t as Component;
                if (c == null)
                    continue;

                var tr = c.transform;
                if (!tr)                // unity missing ref case
                    continue;

                // out of range
                if (Vector2.Distance(transform.position, tr.position) > rangeRadius)
                    continue;

                UnitAudio beamAudio = transform.parent.gameObject.GetComponent<AttackerBuilding>().beamAudio;
                if (!multiple)
                {
                    //beamAudio.PlayAttack();
                    AudioManager.Instance.PlaySFX("Zap0" + Random.Range(1, 4) + "");
                    yield return PlayBeamOnce(tr);
                }
                if (multiple)
                {
                    //beamAudio.PlayAttack();
                    AudioManager.Instance.PlaySFX("Ice0" + Random.Range(1, 6) + "");
                    yield return PlayMultipleBeamsOnce(tr);
                }

                // target may die during animation
                if (t != null && c != null && tr != null && t.GetHP() > 0)
                    t.TakeDamage(damage);

                yield return waitBetweenTargets;
            }


            yield return null;
        }
    }

    List<IDamageable> CalculateTargets()
    {
        targets = Physics2D.OverlapCircleAll(transform.position, rangeRadius)
        .Select(h => h.GetComponentInParent<IDamageable>())
        .Where(d => d != null && !(d is AttackerBuilding) &&
                (!(d is HealerBuilding hb && hb.attackerHealer)))
        .OrderBy(d => Vector2.Distance(transform.position, d.GetTransform().position))
        .ToList();

        return targets;
    }


    IEnumerator PlayBeamOnce(Transform target)
    {
        SetVisualsVisible(true);

        if (!GetVisualsVisible())
            yield break;

        beamObject.GetComponent<SpriteRenderer>().enabled = true;

        // save original position (so we can restore it)
        Vector3 basePos = target.position;

        // start offset at +1 on Y
        Vector3 startPos = basePos + new Vector3(0f, animationOffset, 0f);

        float elapsed = 0f;

        while (elapsed < fireDelay)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fireDelay;

            // fall down
            beamObject.transform.position =
                Vector3.Lerp(startPos, basePos, t);

            yield return null;
        }

        // hide after animation
        beamObject.GetComponent<SpriteRenderer>().enabled = false;

        beamObject.transform.position = basePos;

        SetVisualsVisible(false);
    }

    IEnumerator PlayMultipleBeamsOnce(Transform target)
    {
        SetVisualsVisible(true);
        if (!GetVisualsVisible() || target == null)
            yield break;

        float baseOffset = 1.0f;
        float offsetStep = 0.20f;
        float jitter = 0.12f;

        float fallSpeed = 7.5f;     // falling speed
        float fallDuration = 0.45f; // how long they fall

        Vector3 basePos = target.position;

        var randomizedIndices = Enumerable.Range(0, icicleTransforms.Count)
            .OrderBy(_ => UnityEngine.Random.value)
            .ToList();

        // ---- assign spawn positions ----
        for (int i = 0; i < randomizedIndices.Count; i++)
        {
            int idx = randomizedIndices[i];
            if (idx < 0 || idx >= icicleTransforms.Count) continue;

            var icicle = icicleTransforms[idx];
            if (!icicle) continue;

            float animationOffset =
                baseOffset +
                (i * offsetStep) +
                UnityEngine.Random.Range(-jitter, jitter);

            float horizontalOffset = UnityEngine.Random.Range(0.1f, 1.4f);

            Vector3 startPos =
                basePos +
                new Vector3(horizontalOffset, animationOffset, 0f);

            icicle.position = startPos;
        }

        SetVisualsVisible(true);

        // ---- FALL LOOP
        float t = 0f;

        while (t < fallDuration)
        {
            t += Time.deltaTime;

            foreach (var tr in icicleTransforms)
            {
                if (!tr) continue;

                tr.position += Vector3.down * fallSpeed * Time.deltaTime;
            }

            yield return null;
        }

        // hide after impact
        SetVisualsVisible(false);
    }

    void SetVisualsVisible(bool v)
    {
        foreach (var r in visuals)
            if (r) r.enabled = v;
    }

    bool GetVisualsVisible()
    {
        foreach (var r in visuals)
            if (r.enabled) return true;
        return false;
    }
}
