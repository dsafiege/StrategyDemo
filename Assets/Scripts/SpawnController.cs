using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpawnController : MonoBehaviour
{
    private GameObject bubble;
    [SerializeField] private LayerMask bubbleMask;


    //public List<GameObject> soldiers = new List<GameObject>();
    //private List<List<Vector3>> soldierLocalPaths;
    private GameObject soldierPrefab;
    private Animator bubbleAnimation;
    private Barrack barrack;

    void Awake()
    {
        bubble = gameObject.GetComponent<Barrack>().bubble;

        bubbleAnimation = bubble.GetComponent<Animator>();

        barrack = gameObject.GetComponent<Barrack>();

        //soldierPrefab = barrack.soldierPrefab;


        // fill soldierLocalPaths to desired length,for missing ones add simple single point paths:
        /* while (soldierLocalPaths.Count < 8)
             soldierLocalPaths.Add(new List<Vector3> { new Vector3(0f, -1f, 0f) });*/
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);

            RaycastHit2D hit = Physics2D.Raycast(mousePos, Vector2.zero, Mathf.Infinity, bubbleMask);

            if (hit.collider != null)
            {
                GameObject clicked = hit.collider.gameObject;

                if (clicked == bubble)
                {
                    BubbleClicked();
                }
            }
        }
    }

    private void BubbleClicked()
    {
        AudioManager.Instance.PlaySFX("Bubble");
        StartCoroutine(FadeAndDisable());
        bubble.GetComponent<CircleCollider2D>().enabled = false;

        Transform barrackTransform = transform;

        for (int i = 0; i < barrack.GetLocalPaths().Count; i++)
        {
            Vector3 spawnWorld =
                barrackTransform.TransformPoint(new Vector3(1f, 0f, 0f));

            soldierPrefab = barrack.soldierPrefabs[i];

            Soldier soldier = GameServices.SoldierFactory.Create(
                soldierPrefab,
                spawnWorld,
                barrack,
                i
            );

            List<Vector3> worldPath =
                PathHelpers.LocalOffsetsToWorld(transform, barrack.GetPath(i));

            soldier.FollowPath(worldPath);
        }
    }


    IEnumerator FadeAndDisable()
    {
        yield return null;

        bubbleAnimation.Play("ReverseBubbleAnimation");   // play animation
        print("!");

        // waiting for the animator to update once
        yield return null;

        // wait until the current animation finishes
        while (bubbleAnimation.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            yield return null;
        }

        print("Do i enter here?");
        bubble.SetActive(false);
    }
}
