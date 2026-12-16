using TMPro;
using UnityEngine;

public class Describtion : MonoBehaviour
{
    private TextMeshProUGUI textGui;
    private GameObject DescribItem;

    void Awake()
    {
        //Canvas canvas = gameObject.GetComponent<Canvas>();
        //if (!canvas)
        //{
        //    canvas = gameObject.AddComponent<Canvas>();
        //}
        //canvas.overrideSorting = true;
        //canvas.sortingOrder = 1;
    }

    public void SetText(string str)
    {
        if (!textGui)
        {
            textGui = transform.GetChild(0).GetChild(0).GetComponent<TextMeshProUGUI>();
        }
        textGui.text = str;
    }

    public void SetItem(GameObject obj)
    {
        if (DescribItem == obj)
        {
            gameObject.SetActive(!gameObject.activeSelf);
        }
        else
        {
            DescribItem = obj;
            transform.parent = DescribItem.transform;
            transform.position = DescribItem.transform.position;
            gameObject.SetActive(true);
        }
    }
}
