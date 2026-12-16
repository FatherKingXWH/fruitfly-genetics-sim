using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class TipAni : MonoBehaviour
{
    [SerializeField] private float hideDuration = 0.5f; // 渐隐时长
    [SerializeField] private float stayTime = 2f;       // 停留时长

    private Image img_bg;
    private Text text_content;
    private Sequence tipSequence;

    private void Awake()
    {
        img_bg = GetComponent<Image>();
        text_content = GetComponentInChildren<Text>();
    }

    private void OnEnable()
    {
        // 每次激活时直接显示不透明，然后停留→渐隐→自动隐藏
        ShowImmediately();
    }

    private void ShowImmediately()
    {
        // 停止之前的动画
        tipSequence?.Kill();

        // 直接设为不透明
        img_bg.color = new Color(1, 1, 1, 1);
        if (text_content != null)
            text_content.color = new Color(1, 1, 1, 1);

        // 序列：停留 → 渐隐 → 隐藏物体
        tipSequence = DOTween.Sequence();
        tipSequence.AppendInterval(stayTime);
        tipSequence.Append(img_bg.DOFade(0, hideDuration));
        if (text_content != null)
            tipSequence.Join(text_content.DOFade(0, hideDuration));
        tipSequence.OnComplete(() => gameObject.SetActive(false)); // ★ 关键：渐隐结束后隐藏物体
    }

    // 外部调用立即渐隐并隐藏
    public void PlayHideAnimation()
    {
        tipSequence?.Kill();

        Sequence hideSeq = DOTween.Sequence();
        hideSeq.Append(img_bg.DOFade(0, hideDuration));
        if (text_content != null)
            hideSeq.Join(text_content.DOFade(0, hideDuration));
        hideSeq.OnComplete(() => gameObject.SetActive(false));
    }

    // 按钮点击直接隐藏（不播放渐隐）
    public void OnBtnClick()
    {
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        // 物体被隐藏时停掉动画，防止错乱
        tipSequence?.Kill();
    }
}