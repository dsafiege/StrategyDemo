using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BubbleController : MonoBehaviour
{
    public GameObject bubble;

    private Animator bubbleAnimator;
    // Start is called before the first frame update
    void Start()
    {
        bubbleAnimator = bubble.GetComponent<Animator>();
        StartCoroutine(ShowBubble());
    }

    IEnumerator ShowBubble()
    {
        yield return new WaitForSeconds(2f);

        //bubble.SetActive(true);
        bubbleAnimator.Play("BubbleAnimation");
    }
}
