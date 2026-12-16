using UnityEngine;
using UnityEngine.UI;

public class ScrollSlider : MonoBehaviour
{
    private ScrollRect scrollRect;
    private Slider slider;
    public bool isHorizon;

    void Start()
    {
        slider = GetComponent<Slider>();
        scrollRect = transform.parent.GetComponent<ScrollRect>();

        slider.onValueChanged.AddListener(ChangeSlider);
        scrollRect.onValueChanged.AddListener(SetSlider);
    }

    void SetSlider(Vector2 vec)
    {
        if (isHorizon)
        {
            slider.value = vec.x;
        }
        else
        {
            slider.value = 1 - vec.y;
        }
    }

    void ChangeSlider(float num)
    {
        if (isHorizon)
        {
            scrollRect.horizontalNormalizedPosition = num;
        }
        else
        {
            scrollRect.verticalNormalizedPosition = (1 - num);
        }
    }
}
