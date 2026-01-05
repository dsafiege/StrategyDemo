using TMPro;
using UnityEngine;
using System.Collections;
public class StartButton : MonoBehaviour
{
    private static bool hasStarted = false;
    [SerializeField] float interval = 0.5f;
    TextMeshProUGUI tmp;
    Coroutine flickerRoutine;

    void Awake()
    {
        tmp = GetComponentInChildren<TextMeshProUGUI>();
    }

    void Start()
    {
        // Show only the FIRST time the scene is entered
        gameObject.SetActive(!hasStarted);
    }

    void OnEnable()
    {
        flickerRoutine = StartCoroutine(Flicker());
    }

    void OnDisable()
    {
        if (flickerRoutine != null)
            StopCoroutine(flickerRoutine);
    }

    IEnumerator Flicker()
    {
        while (true)
        {
            tmp.enabled = !tmp.enabled;
            yield return new WaitForSeconds(interval);
        }
    }

    public void OnClickStart()
    {
        AudioManager.Instance.PlaySFX("Click");
        hasStarted = true;
        gameObject.SetActive(false);
    }
}
