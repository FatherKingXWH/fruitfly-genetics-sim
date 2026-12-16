using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle1BackPackView : UIView
{
    public GameObject BackPack;
    public Button backPackButton;
    public Button nextButton;
    public Button takeButton;
    public Button deleteButton;
    public Button closeBackpackButton;
    public Transform backPackParent;
    public Transform itemParent;
    public GameObject toggleItem;
    private Action nextAction;
    private Action backAction;
    private List<DragItem> backPackList = new List<DragItem>();
    private List<DragItem> choosenList;
    private bool insidePack = true;

    // ===== 背包 icon 状态（与 3D 零件双向同步） =====
    // placed  = 零件已从背包取出放到展台 → icon 置灰、不可重复拖出
    // frame   = 该零件当前被选中 → icon 显示与 3D 高亮一致的橙色选中边框
    private class IconVisual
    {
        public GameObject go;
        public Image card;
        public Image thumb;
        public Text label;
        public GameObject frame;
        public Color cardColor;
        public Color thumbColor;
        public Color labelColor;
        public bool placed;
    }
    private readonly Dictionary<string, IconVisual> iconVisuals = new Dictionary<string, IconVisual>();
    private static readonly Color SelectFrameColor = new Color(1f, 0.62f, 0.12f, 1f);
    private static readonly Color PlacedTint = new Color(0.45f, 0.45f, 0.45f, 1f);

    private void ShowBackPack()
    {
        BackPack.SetActive(!BackPack.activeSelf);
    }

    public void ShowBottom(bool show)
    {
        // 显示右侧按钮
        transform.Find("Bottom").gameObject.SetActive(show);
    }

    protected virtual void ButtonEvent()
    {
        Debug.Log("Moudle1BackPackView ButtonEvent()");

        // 停止舞台动作
        Moudle1 moudle = (Moudle1)Main.MoudleControl.moudle;
        moudle.isCanMove = false;

        nextAction?.Invoke();
        //Hide();
    }

    protected virtual void GoBack()
    {
        Debug.Log("GoBack() backAction: " + backAction);
        btn_Guidance.SetActive(false);
        introPanel_Guidance.SetActive(false);
        backAction?.Invoke();
        //Hide();
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }

    public void SetBackAction(Action action = null)
    {
        backAction = action;
    }

    public void GetTable(List<DragItem> itemList)
    {
        Debug.Log("GetTable()");
        for (int i = 0; i < itemParent.childCount; i++)
        {
            Destroy(itemParent.GetChild(i).gameObject);
        }

        choosenList = itemList;
        foreach (DragItem item in itemList)
        {
            GameObject toggle = Instantiate(toggleItem);
            toggle.SetActive(true);
            toggle.transform.parent = itemParent;
            toggle.transform.SetLocalPositionZ(0);
            toggle.transform.localScale = Vector3.one;
            toggle.transform.GetChild(0).GetChild(0).GetComponent<Image>().sprite = Main.DataManager.useAtlas.GetSprite(item.Sprite);
            toggle.GetComponentInChildren<Text>().text = item.Sprite;
        }

        Vector2 sizeDelta = itemParent.GetComponent<RectTransform>().sizeDelta;
        sizeDelta.x = 300 * itemList.Count;
        itemParent.GetComponent<RectTransform>().sizeDelta = sizeDelta;
        itemParent.parent.parent.Find("Slider").gameObject.SetActive(itemParent.GetComponent<RectTransform>().sizeDelta.x > itemParent.parent.GetComponent<RectTransform>().sizeDelta.x);
    }

    void TakeItem()
    {
        Debug.Log("TakeItem() ");
        if (choosenList != null)
        {
            for (int i = 0; i < itemParent.childCount; i++)
            {
                if (itemParent.GetChild(i).GetComponent<Toggle>().isOn)
                {
                    if (!backPackList.Contains(choosenList[i]))
                    {
                        backPackList.Add(choosenList[i]);
                        // 背包第一次拿到零件：5 个机型展台箭头全灭，改为只亮组装台
                        Moudle1 bpMoudle = Main.MoudleControl.moudle as Moudle1;
                        if (bpMoudle != null) bpMoudle.OnBackPackHasItems();

                        GameObject toggle = Instantiate(toggleItem);
                        toggle.SetActive(true);
                        toggle.transform.parent = backPackParent;
                        toggle.transform.SetLocalPositionZ(0);
                        toggle.transform.localScale = Vector3.one;
                        toggle.transform.GetChild(0).GetChild(0).GetComponent<Image>().sprite = Main.DataManager.useAtlas.GetSprite(choosenList[i].Sprite);
                        toggle.GetComponentInChildren<Text>().text = choosenList[i].Sprite;
                    }
                }
            }
        }

        Vector2 sizeDelta = backPackParent.GetComponent<RectTransform>().sizeDelta;
        sizeDelta.y = 240 * ((int)(backPackParent.childCount / 3) + 1);
        backPackParent.GetComponent<RectTransform>().sizeDelta = sizeDelta;
        backPackParent.parent.parent.Find("Slider").gameObject.SetActive(backPackParent.GetComponent<RectTransform>().sizeDelta.y > backPackParent.parent.GetComponent<RectTransform>().sizeDelta.y);
    }

    void RemoveItem()
    {
        for (int i = 0; i < backPackParent.childCount; i++)
        {
            if (backPackParent.GetChild(i).GetComponent<Toggle>().isOn)
            {
                string temp = backPackParent.GetChild(i).GetChild(2).GetComponent<Text>().text;

                for (int j = 0; j < backPackList.Count; j++)
                {
                    if (backPackList[j].Sprite == temp)
                    {
                        Debug.LogError($"删除物品 {temp}");
                        backPackList.Remove(backPackList[j]);
                        break;
                    }
                }
                Destroy(backPackParent.GetChild(i).gameObject);

                for (int j = 0; j < itemParent.childCount; j++)
                {
                    if (itemParent.GetChild(j).GetComponentInChildren<Text>().text == backPackParent.GetChild(i).GetComponentInChildren<Text>().text)
                    {
                        itemParent.GetChild(j).GetComponent<Toggle>().isOn = false;
                    }
                }
            }
        }

        Vector2 sizeDelta = backPackParent.GetComponent<RectTransform>().sizeDelta;
        sizeDelta.y = 240 * ((int)(backPackParent.childCount / 3) + 1);
        backPackParent.GetComponent<RectTransform>().sizeDelta = sizeDelta;
        backPackParent.parent.parent.Find("Slider").gameObject.SetActive(backPackParent.GetComponent<RectTransform>().sizeDelta.y > backPackParent.parent.GetComponent<RectTransform>().sizeDelta.y);
    }

    void CloseBackPack()
    {
        BackPack.SetActive(false);
    }

    public void Action1State()
    {
        Debug.Log("Action1State()");
        closeBackpackButton.onClick.AddListener(CloseBackPack);

        backPackButton.SetActive(true);
        for (int i = 0; i < itemParent.childCount; i++)
        {
            Destroy(itemParent.GetChild(i).gameObject);
        }

        backPackButton.onClick.RemoveAllListeners();
        backPackButton.onClick.AddListener(ShowBackPack);

        takeButton.onClick.RemoveAllListeners();
        takeButton.onClick.AddListener(TakeItem);
        takeButton.GetComponentInChildren<Text>().text = "拿取";

        deleteButton.onClick.RemoveAllListeners();
        deleteButton.onClick.AddListener(RemoveItem);

        nextButton.onClick.RemoveAllListeners();
        nextButton.onClick.AddListener(ButtonEvent);
        nextButton.GetComponentInChildren<Text>().text = "关闭";
    }

    public GameObject btn_Guidance;
    public GameObject introPanel_Guidance;
    public void Action2State()
    {
        Debug.Log("Action2State()");
        takeButton.onClick.RemoveAllListeners();

        takeButton.onClick.AddListener(GoBack);
        takeButton.GetComponentInChildren<Text>().text = "退出";

        btn_Guidance.SetActive(true);
        introPanel_Guidance.SetActive(true);
        //Moudle1 moudle = (Moudle1)Main.MoudleControl.moudle;
        //takeButton.onClick.AddListener(() =>
        //{
        //// 隐藏右侧按钮
        //transform.Find("Bottom").gameObject.SetActive(false);

        //// 相机镜头回移
        //Main.CameraControl.MoveCamera(FindObjectOfType<FirstPersonController>().transform.Find("CamPos"), delegate
        //{
        //    moudle.Action1(null);

        //    // 恢复移动
        //    FindObjectOfType<FirstPersonController>().enabled = true;
        //});

        //// 隐藏右侧按钮
        //transform.Find("Bottom").gameObject.SetActive(false);
        //// 【退出】事件
        //Main.UI.ShowOrLoadView<Moudle1BackPackView>().SetAction(delegate
        //{
        //    Main.UI.ShowOrLoadView<Moudle1BackPackView>().ShowBottom(false);
        //});
        //// 切换状态
        //Action1State();
        //// 相机镜头回移
        //Main.CameraControl.MoveCamera(FindObjectOfType<FirstPersonController>().transform.Find("CamPos"), delegate
        //{
        //    FindObjectOfType<FirstPersonController>().enabled = true;
        //    Transform DragItems = GameObject.Find("DragItems").transform;
        //    for (int i = 0; i < DragItems.childCount; i++)
        //    {
        //        int j = i;
        //        DragItems.GetChild(i).gameObject.SetClick(delegate
        //        {
        //            List<DragItem> dragList = (List<DragItem>)Main.DataManager.Moudle1DragItem.GetFieldValue($"DragItem{j + 1}");
        //            Main.UI.ShowOrLoadView<Moudle1BackPackView>().GetTable(dragList);
        //            Main.UI.ShowOrLoadView<Moudle1BackPackView>().ShowBottom(true);
        //        });
        //    }

        //    Transform PackItem = GameObject.Find("PackItem").transform;
        //    PackItem.gameObject.SetClick(delegate
        //    {
        //        PackItem.gameObject.SetClick(null);
        //    });
        //});
        //});



        nextButton.onClick.RemoveAllListeners();
        nextButton.onClick.AddListener(ButtonEvent);
        nextButton.GetComponentInChildren<Text>().text = "组装完成";

        BackPack.SetActive(false);
        backPackButton.SetActive(false);
        for (int i = 0; i < itemParent.childCount; i++)
        {
            Destroy(itemParent.GetChild(i).gameObject);
        }

        iconVisuals.Clear();
        for (int i = 0; i < backPackList.Count; i++)
        {
            GameObject toggle = Instantiate(toggleItem);
            toggle.transform.Find("Background").gameObject.SetActive(false);
            toggle.SetActive(true);
            toggle.transform.SetParent(itemParent);
            toggle.transform.SetLocalPositionZ(0);
            toggle.transform.localScale = Vector3.one;
            toggle.transform.GetChild(0).GetChild(0).GetComponent<Image>().sprite = Main.DataManager.useAtlas.GetSprite(backPackList[i].Sprite);
            toggle.GetComponentInChildren<Text>().text = backPackList[i].Sprite;
            toggle.GetComponent<Toggle>().interactable = false;
            toggle.name = backPackList[i].Sprite;

            RegisterIcon(toggle, backPackList[i].Sprite);
            toggle.AddBeginDrag(StartDrag);
            toggle.AddDrag(Drag);
            toggle.AddEndDrag(EndDrag);
            toggle.SetClick(OnIconClick);   // 点 icon 也能选中对应的 3D 零件
        }

        Vector2 sizeDelta = itemParent.GetComponent<RectTransform>().sizeDelta;
        sizeDelta.x = 300 * backPackList.Count;
        itemParent.GetComponent<RectTransform>().sizeDelta = sizeDelta;
        itemParent.parent.parent.Find("Slider").gameObject.SetActive(
            itemParent.GetComponent<RectTransform>().sizeDelta.x > itemParent.parent.GetComponent<RectTransform>().sizeDelta.x);
    }

    // 给 icon 记录原始颜色，并生成默认隐藏的橙色空心选中框。
    // 全部运行时生成，不改 prefab；框挂在卡片 Image 下，不受 GridLayoutGroup 摆布。
    // 不能用 UI.Outline：卡片是实心矩形，Outline 会把整块卡片染色而不是只画边框。
    void RegisterIcon(GameObject toggle, string key)
    {
        if (toggle == null || string.IsNullOrEmpty(key)) return;
        Image card = toggle.transform.GetChild(0).GetComponent<Image>();
        Image thumb = toggle.transform.GetChild(0).GetChild(0).GetComponent<Image>();
        Text label = toggle.GetComponentInChildren<Text>();
        if (card == null || thumb == null) return;

        GameObject frame = new GameObject("__SelectFrame", typeof(RectTransform));
        frame.transform.SetParent(card.transform, false);
        RectTransform frt = frame.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        AddFrameEdge(frame.transform, "Top",    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -3f), new Vector2(0f, 0f));
        AddFrameEdge(frame.transform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),  new Vector2(0f, 3f));
        AddFrameEdge(frame.transform, "Left",   new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f),  new Vector2(3f, 0f));
        AddFrameEdge(frame.transform, "Right",  new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-3f, 0f), new Vector2(0f, 0f));
        frame.SetActive(false);

        iconVisuals[key] = new IconVisual
        {
            go = toggle,
            card = card,
            thumb = thumb,
            label = label,
            frame = frame,
            cardColor = card.color,
            thumbColor = thumb.color,
            labelColor = label != null ? label.color : Color.white,
            placed = false
        };
    }

    // 选中框的一条边：3px 纯色 Image，锚点贴在卡片四边
    void AddFrameEdge(Transform parent, string edgeName, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        GameObject edge = new GameObject(edgeName, typeof(RectTransform));
        edge.transform.SetParent(parent, false);
        RectTransform rt = edge.GetComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = oMin;
        rt.offsetMax = oMax;
        Image img = edge.AddComponent<Image>();
        img.color = SelectFrameColor;   // 与 3D 选中的橙色描边同色
        img.raycastTarget = false;
    }

    // 零件取出（置灰）/ 右键放回背包（恢复原色）
    public void SetItemPlaced(string key, bool placed)
    {
        IconVisual v;
        if (key == null || !iconVisuals.TryGetValue(key, out v)) return;
        v.placed = placed;
        v.card.color = placed ? v.cardColor * PlacedTint : v.cardColor;
        v.thumb.color = placed ? v.thumbColor * PlacedTint : v.thumbColor;
        if (v.label != null) v.label.color = placed ? v.labelColor * PlacedTint : v.labelColor;
    }

    public bool IsItemPlaced(string key)
    {
        IconVisual v;
        return key != null && iconVisuals.TryGetValue(key, out v) && v.placed;
    }

    // 同一时刻只让一个 icon 显示橙色选中边框；传 null 全部清除
    public void SetItemSelected(string key)
    {
        foreach (KeyValuePair<string, IconVisual> kv in iconVisuals)
        {
            IconVisual v = kv.Value;
            if (v.frame == null) continue;
            v.frame.SetActive(key != null && kv.Key == key);
        }
    }

    // 点 icon：选中 / 再点取消选中对应 3D 零件（3D 高亮由 Moudle1 同步回来）
    void OnIconClick(GameObject obj)
    {
        Moudle1 moudle = (Moudle1)Main.MoudleControl.moudle;
        if (moudle != null) moudle.SelectPartBySprite(obj.name);
    }

    // 自检：报告每个 icon 的置灰与选中框状态
    public string ReportIconStates()
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (KeyValuePair<string, IconVisual> kv in iconVisuals)
            sb.Append(kv.Key).Append(":placed=").Append(kv.Value.placed)
              .Append(",frame=").Append(kv.Value.frame != null && kv.Value.frame.activeSelf)
              .Append("; ");
        return sb.ToString();
    }

    // 自检：模拟「从背包拖出并放置完成」，走真实的 StartDrag 链路。
    // 桥接发不出 BeginDrag/EndDrag 手势，只能补上 DragItem 里「按住左键激活零件」这一步。
    public string DebugPlaceItem(string key)
    {
        IconVisual v;
        if (!iconVisuals.TryGetValue(key, out v)) return "icon not found: " + key;
        StartDrag(v.go);
        Moudle1 moudle = (Moudle1)Main.MoudleControl.moudle;
        if (moudle != null)
        {
            if (moudle.dragTf != null) moudle.dragTf.gameObject.SetActive(true);
            moudle.isBackPackDragging = false;
        }
        return ReportIconStates();
    }

    void StartDrag(GameObject obj)
    {
        //obj.transform.parent.GetComponent<GridLayoutGroup>().enabled = false;
        Moudle1 moudle = (Moudle1)Main.MoudleControl.moudle;
        if (!moudle) return;
        // 已取出的零件 icon 处于置灰态，不能再拖出第二份；
        // 右键放回背包、icon 恢复原色后才重新可拖。
        if (IsItemPlaced(obj.name)) return;

        moudle.dragTf = moudle.GetItem(moudle.PackItem, obj.name);
        if (moudle.dragTf == null) return;
        // 通知模块进入「背包拖拽」模式：此期间不做 UI 遮挡拦截、不重置 dragTf
        moudle.isBackPackDragging = true;
        // 拖出来的零件不应自带高亮：清掉上一次残留的悬浮 / 选中描边，
        // 之后只有「鼠标移上去」或「点击」才亮。
        moudle.ClearPartHighlight();
        moudle.MarkPlaced(obj.name, moudle.dragTf);
        SetItemPlaced(obj.name, true);   // 从背包取出 → icon 置灰

        Debug.Log("StartDrag() dragTf: " + moudle.dragTf);
    }

    public void SetInside(bool isInside)
    {
        insidePack = isInside;
    }

    Vector2 mousePosition;
    void Drag(GameObject obj)
    {
        //RectTransformUtility.ScreenPointToLocalPointInRectangle(Main.UI.Canvas.GetComponent<RectTransform>(), Input.mousePosition + new Vector3(Screen.width / 2, 0), Main.UI.Canvas.worldCamera, out mousePosition);//-Screen.height / 2
        //obj.GetComponent<RectTransform>().anchoredPosition = mousePosition + Vector2.up * 250;
    }

    void EndDrag(GameObject obj)
    {
        Moudle1 moudle = (Moudle1)Main.MoudleControl.moudle;
        // 无论 insidePack 取值如何都必须退出背包拖拽模式，
        // 否则 Moudle1.DragItem 会一直卡在背包分支，3D 选中/悬浮全部失效
        if (moudle)
        {
            moudle.isBackPackDragging = false;
            // 放置完成后仍不带任何高亮，等鼠标移上去 / 点击再亮
            moudle.ClearPartHighlight();
        }

        if (!insidePack)
        {
            //obj.transform.parent.GetComponent<GridLayoutGroup>().enabled = true;
            return;
        }

        if (moudle)
        {
            moudle.dragTf = null;

            //Transform item = moudle.GetItem(moudle.PackItem, obj.name);
            //item.gameObject.SetActive(true);
        }

        //obj.transform.parent.GetComponent<GridLayoutGroup>().enabled = true;
    }
}
