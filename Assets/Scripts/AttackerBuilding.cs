using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public interface IDamageable
{
    int GetHP();
    void TakeDamage(int amount);
    Transform GetTransform();
}

public class AttackerBuilding : Building
{
    [Header("Attack Settings")]
    public float rangeRadius = 3f;
    public int damage = 10;
    public float fireDelay = 0.5f;

    [Header("References")]
    //public Animator beamAnimator;
    //public GameObject beamObject;
    public SpriteRenderer rangeCircle;

    public float animationOffset = 0f;
    public bool multiple = false;
    public UnitAudio beamAudio;


    bool isAttacking = false;

    int safety = 0;

    public List<BeamController> beams = new();

    protected override void Awake()
    {
        base.Awake();
        beams.AddRange(GetComponentsInChildren<BeamController>(true));

        foreach (var beam in beams)
            beam.AssignBeam(multiple, rangeRadius, damage, animationOffset, fireDelay);
        Debug.Log("Found beams = " + beams.Count);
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
            foreach (var beam in beams)
            {
                beam.gameObject.SetActive(true);
                beam.StartAttack();
            }
           
            isAttacking = true;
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

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, rangeRadius);
    }
}


