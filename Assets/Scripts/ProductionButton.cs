using UnityEngine;
using UnityEngine.UI;

public class ProductionButton : MonoBehaviour
{
    public GameObject buildingPrefab; // simple prefab used for preview or final
    BuildingData data;
    //public GameObject previewParent;

    void Start()
    {
        data = buildingPrefab.GetComponent<Building>().data;
        this.GetComponent<Button>().onClick.AddListener(OnClicked);
    }

    void OnClicked()
    {
        //if (!HasAnyActiveChild(previewParent))
        //{
            PlacementController pc = FindObjectOfType<PlacementController>();
            pc.StartPlacement(data, buildingPrefab);
        //}

        InfoPanelController.Instance.AssignInfo(data);
        AudioManager.Instance.PlaySFX("Click");
    }

    /*bool HasAnyActiveChild(GameObject parent)
    {
        foreach (Transform child in parent.transform)
        {
            if (child.gameObject.activeInHierarchy)
                return true;
        }
        return false;
    }*/
}



