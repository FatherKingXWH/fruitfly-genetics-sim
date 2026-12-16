using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2WorkerArchitectureView : UIView
{
    public Button nextButton;
    private Action nextAction;

    public RectTransform content;   // ScrollRect 的 Content
    public GameObject item;         // 员工节点预制体（必须有 Text 组件）

    // 固定5个等级（按从上到下顺序）
    private List<string> levelOrder = new List<string> { "一级", "二级", "三级", "四级", "五级" };

    // 每个单元格的固定宽度（可根据实际 item 尺寸调整）
    private float cellWidth = 120f;
    private float cellHeight = 40f;

    // 布局参数（反馈第35条后调整：格间距 200->40，左缩进 100->60，行距改正值 55 供竖线穿行）
    private float cellSpacing = 40f;
    private float rowPaddingLeft = 60f;
    private float rowSpacingY = 55f;

    // 部门配色（暖色调，中等明度偏暗，白字清晰；与 TableView 部门下拉 5 个预设一一对应）
    private static readonly Dictionary<string, Color> deptColors = new Dictionary<string, Color>
    {
        { "销售部", new Color(0.557f, 0.247f, 0.286f) },  // 酒红   #8E3F49
        { "市场部", new Color(0.290f, 0.624f, 0.835f) },  // 天蓝   #4A9FD5
        { "生产部", new Color(0.737f, 0.549f, 0.235f) },  // 芥末黄 #BC8C3C
        { "研发部", new Color(0.478f, 0.290f, 0.388f) },  // 梅子紫 #7A4A63
        { "财务部", new Color(0.690f, 0.416f, 0.259f) },  // 陶土橙 #B06A42
    };
    private static readonly Color fallbackDeptColor = new Color(0.45f, 0.42f, 0.40f); // 未知部门兜底暖灰

    private Color GetDeptColor(string dept)
    {
        return deptColors.TryGetValue(dept, out Color c) ? c : fallbackDeptColor;
    }

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        if (!nextButton)
            nextButton = GetComponentInChildren<Button>();
        nextButton.onClick.AddListener(ButtonEvent);
    }

    public void SetWorkers(List<Worker> workers)
    {
        if (workers == null || workers.Count == 0)
        {
#if UNITY_EDITOR
            // 只有模拟数据开关打开时才自动注入；正常流程一律清空，与发布版行为一致
            if (Moudle2.UseMockData)
            {
                Debug.LogWarning("[ArchitectureView] workers 为空，已填入随机模拟数据（模拟数据开关已打开）");
                SimulateData_Random();
                return;
            }
#endif
            ClearContent();
            return;
        }

        // 反馈第43条重构：
        // 1. 每层只建"实际有人"的格子，从左往右按部门顺序排，不再按"各部门最大人数"铺满占位格
        // 2. 空层级（该层没人）仍保留空行占位，保持 5 层的纵向结构
        // 3. 同部门相邻格子之间画水平连线
        // 4. 格子按部门配色（5 个预设部门 5 种颜色），竖线颜色跟随
        // 5. Content 宽度 = 最宽行的实测宽度

        // 部门排序（本次反馈）：优先沿用"上方各层出现过的部门顺序"
        // 例：上面是 市场→生产→销售，下面这层有这三个部门时就按 市场→生产→销售 排；
        //     上层没出现过的部门按名称兜底，排在这些部门之后。
        // 逐层累积：每层排完，把本层新出现的部门追加进顺序表，供下一层参考。
        List<List<Worker>> rowWorkersList = new List<List<Worker>>();
        List<string> ancestorDeptOrder = new List<string>();
        for (int levelIdx = 0; levelIdx < levelOrder.Count; levelIdx++)
        {
            string lv = levelOrder[levelIdx];
            List<Worker> row = workers.Where(w => w.level == lv)
                                      .OrderBy(w =>
                                      {
                                          int idx = ancestorDeptOrder.IndexOf(w.department);
                                          return idx >= 0 ? idx : int.MaxValue;
                                      })
                                      .ThenBy(w => w.department)   // 上层没出现过的部门，按名称兜底
                                      .ToList();

            // 本层首次出现的部门，追加到顺序表末尾
            foreach (Worker w in row)
            {
                if (!ancestorDeptOrder.Contains(w.department))
                    ancestorDeptOrder.Add(w.department);
            }

            rowWorkersList.Add(row);
        }

        ClearContent();
        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        if (vlg == null)
            vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.padding = new RectOffset(0, 0, 0, 0);
        vlg.childControlWidth = true;    // 行宽 = 行内容实际宽度（配合 forceExpand 关闭）
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;
        vlg.childControlHeight = false;
        vlg.childScaleWidth = false;
        vlg.childScaleHeight = false;
        vlg.spacing = rowSpacingY;

        // 移除可能存在的 ContentSizeFitter（由我们手动控制大小）
        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        if (fitter != null) DestroyImmediate(fitter);

        // 记录每层每格的引用，布局定型后统一画树形连线
        List<List<RectTransform>> rowCellRects = new List<List<RectTransform>>();
        List<List<bool>> rowFirstFlags = new List<List<bool>>();
        List<RectTransform> rowRects = new List<RectTransform>();
        for (int i = 0; i < levelOrder.Count; i++)
        {
            rowCellRects.Add(new List<RectTransform>());
            rowFirstFlags.Add(new List<bool>());
        }

        // 创建每个层级的行（Level_0 ~ Level_4，空层也建行占位）
        for (int levelIdx = 0; levelIdx < levelOrder.Count; levelIdx++)
        {
            string level = levelOrder[levelIdx];

            // 创建行对象（水平布局）
            GameObject rowObj = new GameObject($"Level_{levelIdx}", typeof(RectTransform));
            rowObj.transform.SetParent(content, false);
            RectTransform rowRect = rowObj.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0, 1);
            rowRect.anchorMax = new Vector2(0, 1);   // 点锚，宽度由行内容决定
            rowRect.pivot = new Vector2(0, 1);
            rowRect.sizeDelta = new Vector2(0, cellHeight);

            HorizontalLayoutGroup hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
            hlg.padding.left = (int)rowPaddingLeft;
            hlg.padding.right = (int)rowPaddingLeft;
            hlg.padding.top = 0;
            hlg.childAlignment = TextAnchor.UpperLeft;
            hlg.childControlWidth = false;   // 子物体宽度由 LayoutElement 固定
            hlg.childControlHeight = false;
            hlg.childScaleWidth = false;
            hlg.childScaleHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.spacing = cellSpacing;

            // 每行添加 LayoutElement 使其在垂直布局中占位（空行也占位）
            LayoutElement rowLe = rowObj.AddComponent<LayoutElement>();
            rowLe.preferredHeight = cellHeight;
            rowLe.minHeight = cellHeight;

            // 该层员工：从左往右按部门顺序排
            List<Worker> rowWorkers = rowWorkersList[levelIdx];

            for (int i = 0; i < rowWorkers.Count; i++)
            {
                Worker worker = rowWorkers[i];
                // 已按部门排序，前一个格子部门不同 = 本行该部门最左的一个
                bool isFirstOfDept = (i == 0 || rowWorkers[i - 1].department != worker.department);
                // 创建单元格容器
                GameObject cell = new GameObject($"Cell_{worker.name}", typeof(RectTransform));
                cell.transform.SetParent(rowObj.transform, false);
                RectTransform cellRect = cell.GetComponent<RectTransform>();
                cellRect.sizeDelta = new Vector2(cellWidth, cellHeight);
                LayoutElement le = cell.AddComponent<LayoutElement>();
                le.preferredWidth = cellWidth;
                le.preferredHeight = cellHeight;
                le.minWidth = cellWidth;
                le.minHeight = cellHeight;

                // 放置员工节点
                GameObject itemObj = Instantiate(item, cell.transform);
                itemObj.transform.localScale = Vector3.one;
                itemObj.transform.localPosition = Vector3.zero;

                // 收缩 item 到格子尺寸（原 item 尺寸偏大，间距缩小后会互相重叠）
                RectTransform itemRect = itemObj.GetComponent<RectTransform>();
                itemRect.anchorMin = new Vector2(0.5f, 0.5f);
                itemRect.anchorMax = new Vector2(0.5f, 0.5f);
                itemRect.pivot = new Vector2(0.5f, 0.5f);
                itemRect.anchoredPosition = Vector2.zero;
                itemRect.sizeDelta = new Vector2(cellWidth, cellHeight);

                Color deptColor = GetDeptColor(worker.department);

                // 格子底色按部门；底图 sprite 置空，避免原始图颜色与 tint 相乘导致发暗发灰
                Image bg = itemObj.GetComponent<Image>();
                if (bg != null)
                {
                    bg.sprite = null;
                    bg.color = deptColor;
                }

                // 文本（原 Text 区域 160 宽 > 格子 120，收缩到格子内；Best Fit 在原 Overflow 模式下不生效，改为按字数直接算字号）
                Text txt = itemObj.transform.GetChild(0).GetComponent<Text>();
                if (txt != null)
                {
                    RectTransform txtRect = txt.transform as RectTransform;
                    txtRect.anchorMin = Vector2.zero;
                    txtRect.anchorMax = Vector2.one;
                    txtRect.offsetMin = Vector2.zero;
                    txtRect.offsetMax = Vector2.zero;
                    txt.text = worker.name + " " + worker.department;
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                    txt.verticalOverflow = VerticalWrapMode.Overflow;
                    txt.resizeTextForBestFit = false;
                    // 中文字宽≈字号，按格宽/字数算，留 8% 余量，限制 9~18
                    int len = Mathf.Max(1, txt.text.Length);
                    txt.fontSize = Mathf.Clamp(Mathf.FloorToInt(cellWidth * 0.92f / len), 9, 18);
                    txt.color = Color.white;    // 深色底配白字
                }
                else
                {
                    Debug.LogWarning("item 缺少 Text 组件");
                }

                // item 自带的竖线全部关掉：长度/位置写死在预制体里，跨空层和多部门分支都画不准，
                // 统一由布局定型后的 DrawTreeLinks 绘制（主干 + 分配横线 + 下引竖线）
                if (itemObj.transform.childCount > 1)
                    itemObj.transform.GetChild(1).gameObject.SetActive(false);

                // 同部门相邻格子之间画水平连线（统一白色、4px，向左跨过格间距）
                if (!isFirstOfDept)
                    CreateHorizontalLink(cell.transform);

                itemObj.SetActive(true);    // item 模板在 prefab 中默认隐藏，实例化后必须激活
                cell.SetActive(true);

                rowCellRects[levelIdx].Add(cellRect);
                rowFirstFlags[levelIdx].Add(isFirstOfDept);
            }

            rowObj.SetActive(true);
            rowRects.Add(rowRect);
        }

        // Content 宽度 = 最宽行的实测宽度（先撑大避免行被压缩，重建后逐行读取）
        content.sizeDelta = new Vector2(4000, content.sizeDelta.y);
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        float maxRowWidth = 0f;
        foreach (RectTransform r in rowRects)
            maxRowWidth = Mathf.Max(maxRowWidth, r.rect.width);
        float totalHeight = levelOrder.Count * cellHeight
                          + (levelOrder.Count - 1) * rowSpacingY + 20;
        content.sizeDelta = new Vector2(maxRowWidth + 20, totalHeight);
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);

        // 布局定型后再画线，这时读到的格子坐标才是最终位置
        Canvas.ForceUpdateCanvases();   // RectTransform 矩阵是延迟更新的，读坐标前强制刷新一次
        DrawTreeLinks(rowCellRects, rowFirstFlags);
    }

    // 树形连线（本次反馈：多部门要补分支线，统一走最左主干道）
    // 对每个"有人"的层 L，找到下面最近的"有人"层 L'：
    //   ① 主干竖线：L 层最左格子底部 → 层间分配线（穿过空层直达 L' 上方）
    //   ② 分配横线：主干 → L' 层每个"部门组第一个人"的正上方
    //   ③ 下引竖线：分配线 → 该格顶部
    // 注意：坐标一律用 content.InverseTransformPoint 换算（content 的矩阵早已生效），
    // 不要用临时新建节点做换算——新建 RectTransform 的矩阵要帧末才更新，立刻读全是脏数据
    private void DrawTreeLinks(List<List<RectTransform>> rowCells, List<List<bool>> rowFirstFlags)
    {
        if (rowCells.Count == 0) return;

        Vector2 anchor = content.pivot;   // 点锚对准 pivot，则 anchoredPosition 与 InverseTransformPoint 坐标同原点
        int lineCount = 0;
        var log = new System.Text.StringBuilder();

        for (int lv = 0; lv < rowCells.Count; lv++)
        {
            if (rowCells[lv].Count == 0) continue;

            // 下面最近的"有人"层
            int next = -1;
            for (int k = lv + 1; k < rowCells.Count; k++)
            {
                if (rowCells[k].Count > 0) { next = k; break; }
            }
            if (next < 0) break;    // 已经是最后一个有人层

            Vector2 curPos = content.InverseTransformPoint(rowCells[lv][0].position);
            Vector2 nextPos = content.InverseTransformPoint(rowCells[next][0].position);
            float trunkX = curPos.x;
            float curBottom = curPos.y - cellHeight * 0.5f;
            float nextTop = nextPos.y + cellHeight * 0.5f;
            float midY = (curBottom + nextTop) * 0.5f;   // 分配线：两层之间居中

            // ① 主干竖线（上端插进本格底部 3px）
            if (DrawVLine(trunkX, curBottom + 3f, midY, anchor)) lineCount++;
            log.Append($"\n  L{lv}→L{next} 主干 x={trunkX:F1} y:[{curBottom + 3f:F1}→{midY:F1}]");

            for (int i = 0; i < rowCells[next].Count; i++)
            {
                if (!rowFirstFlags[next][i]) continue;   // 只连每个部门组的第一个人，组内靠兄弟横线

                Vector2 p = content.InverseTransformPoint(rowCells[next][i].position);
                float cellTop = p.y + cellHeight * 0.5f;

                // ② 分配横线（目标与主干同 x 时自动跳过）
                if (DrawHLine(trunkX, p.x, midY, anchor)) lineCount++;
                // ③ 下引竖线（下端插进格顶 3px）
                if (DrawVLine(p.x, midY, cellTop - 3f, anchor)) lineCount++;
                log.Append($"\n    分支→格{i} x={p.x:F1}");
            }
        }

        Debug.Log($"[ArchitectureView] 树形连线 {lineCount} 条 | content rect={content.rect} pivot={content.pivot}" + log);
    }

    private bool DrawHLine(float x1, float x2, float y, Vector2 anchor)
    {
        if (Mathf.Abs(x2 - x1) < 1f) return false;
        CreateLine("Line_H", new Vector2(Mathf.Abs(x2 - x1), 4f),
                   new Vector2((x1 + x2) * 0.5f, y), anchor);
        return true;
    }

    private bool DrawVLine(float x, float y1, float y2, Vector2 anchor)
    {
        if (Mathf.Abs(y2 - y1) < 1f) return false;
        CreateLine("Line_V", new Vector2(4f, Mathf.Abs(y2 - y1)),
                   new Vector2(x, (y1 + y2) * 0.5f), anchor);
        return true;
    }

    // 线直接挂在 content 下（渲染在各行之上），ignoreLayout 不参与 VerticalLayoutGroup 排版
    private void CreateLine(string name, Vector2 size, Vector2 pos, Vector2 anchor)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(content, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        obj.GetComponent<Image>().color = Color.white;
        LayoutElement le = obj.AddComponent<LayoutElement>();
        le.ignoreLayout = true;
    }

    // 同部门相邻格子之间的水平连线：挂在后一个格子左侧，向左跨过格间距
    // 修复：原 pivot(0,0.5)+x=0 会让横线向右长进格子内部；改 pivot(1,0.5) 让右端贴住格子左边缘
    private void CreateHorizontalLink(Transform cell)
    {
        GameObject link = new GameObject("HLink", typeof(RectTransform), typeof(Image));
        link.transform.SetParent(cell, false);
        RectTransform rt = link.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = Vector2.zero;                 // 右端在格子左边缘中点
        rt.sizeDelta = new Vector2(cellSpacing + 2f, 4f);   // 向左跨过间距，4px 粗
        Image img = link.GetComponent<Image>();
        img.color = Color.white;                            // 连线统一白色
    }

    private void ClearContent()
    {
        // Destroy 是帧末才真正移除，先 SetActive(false) 让布局立刻跳过，
        // 否则重复 SetWorkers 时旧行还参与本次排版，Content 会越算越宽
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Transform child = content.GetChild(i);
            child.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(child.gameObject);
            else DestroyImmediate(child.gameObject);   // 编辑模式（右键菜单预览）必须立即销毁
        }
    }

#if UNITY_EDITOR
    // 布局核对用（Inspector 组件标题右键）：
    //   ① 随机模拟数据 —— 每点一次换一套，验证各种层级/部门组合
    //   ② 固定样例 —— 锁死 seed，方便复现某一套问题
    [ContextMenu("填入随机模拟数据")]
    public void SimulateData_Random()
    {
        SetWorkers(Moudle2.BuildMockWorkers());
    }

    [ContextMenu("填入固定样例(seed=20261105)")]
    public void SimulateData_Debug()
    {
        SetWorkers(Moudle2.BuildMockWorkers(20261105));
    }

    [ContextMenu("填入压力数据(24人/最宽行12人)")]
    public void SimulateData_Stress()
    {
        SetWorkers(Moudle2.BuildStressWorkers());
    }
#endif

    protected virtual void ButtonEvent()
    {
        nextAction?.Invoke();
        Hide();
    }

    public void SetAction(Action action = null)
    {
        nextAction = action;
    }
}