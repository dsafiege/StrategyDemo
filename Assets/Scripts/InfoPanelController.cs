using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;


public class InfoPanelController : MonoBehaviour
{
    public static InfoPanelController Instance { get; private set; }
    public Image buildingImage;
    public TMP_Text nameT;
    public TMP_Text type;
    public TMP_Text[] soldierAmount;
    public GameObject noPanel;
    public TMP_Text noPanelTxt;
    public Button pausePanelButton;

    public Button pauseButton;
    public Button resetButton;
    public Button muteButton;

    public GameObject container;

    private bool isPaused = false;
    private bool isMuted = false;

    private void Awake()
    {
        container.SetActive(false);
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        pauseButton.onClick.AddListener(OnPause);
        resetButton.onClick.AddListener(OnReset);
        muteButton.onClick.AddListener(OnMute);

        pausePanelButton.onClick.AddListener(OnResume);

    }

    public void AssignInfo(BuildingData data)
    {
        int soldierCount = 0;
        int eliteCount = 0;
        int wizardCount = 0;

        foreach(var s in data.soldiers)
        {
            if (s == SoldierType.defaultSoldier) ++soldierCount;
            if (s == SoldierType.eliteSoldier) ++eliteCount;
            if (s == SoldierType.wizardSoldier) ++wizardCount;
        }

        print(data.name);
        print(" " + soldierCount + " " + eliteCount + " " + wizardCount);

        SetInfo(true);
        buildingImage.sprite = data.previewSprite;
        nameT.text = data.buildingName;
        type.text = "<" + data.type.ToString() + ">";
        if (data.type == BuildingType.Barrack) type.color = Color.red;
        if (data.type == BuildingType.Heal) type.color = Color.green;
        if (data.type == BuildingType.Attack) type.color = Color.cyan;
        soldierAmount[0].text = "x" + soldierCount;
        soldierAmount[1].text = "x" + eliteCount;
        soldierAmount[2].text = "x" + wizardCount;

        bool hasProduct = false;
        if (data.type.ToString() == "Barrack") hasProduct = true;
        soldierAmount[0].transform.parent.gameObject.SetActive(hasProduct);
        soldierAmount[1].transform.parent.gameObject.SetActive(hasProduct);
        soldierAmount[2].transform.parent.gameObject.SetActive(hasProduct);
        noPanel.SetActive(!hasProduct);
        AddDescription(data.buildingName);
    }

    public void SetInfo(bool open)
    {
        container.SetActive(open);
    }

    public void OnPause()
    {
        AudioManager.Instance.PlaySFX("Click");

        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;

        AudioListener.volume = isPaused ? 0f : 1f;
        pausePanelButton.transform.parent.gameObject.SetActive(isPaused);
    }

    public void OnResume()
    {
        print("???");
        OnPause();
    }

    public void OnReset()
    {
        AudioManager.Instance.PlaySFX("Click");

        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void OnMute()
    {
        isMuted = !isMuted;
        AudioListener.volume = isMuted ? 0f : 1f;
    }

    public void AddDescription(string name)
    {
        if (name == "Angel Statue")
            noPanelTxt.text = "Utilizes Holy Thunder to attack non-Statues and non-Statue healers.\n(High-Range)";
        if (name == "Gin Statue")
            noPanelTxt.text = "Utilizes Magnificent Ice to attack non-Statues and non-Statue healers.\n(Low-Range)";
        if (name == "Power Plant")
            noPanelTxt.text = "Heals <Barrack> <Unit> and <Healer> except Counter Plant.\n(Low-Range)";
        if (name == "Mother Plant")
            noPanelTxt.text = "Heals <Barrack> <Unit> and <Healer> except Counter Plant and itself.\n(High-Range)";
        if (name == "Counter Plant")
            noPanelTxt.text = "Heals <Attack> and itself only.\n(Low-Range)";
    }
}
