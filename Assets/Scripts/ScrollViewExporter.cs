
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：ScrollViewExporter.cs
* 文件版本：1.0
* 创建时间：2025/06/15 05:22:56
* 作者名称：NoName
* 文件描述：

*****************************************************/

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;

using WisdomTree.Common.Function;
using SK.Framework;

public class ScrollViewExporter : MonoBehaviour
{
    //public ScrollRect scrollView;
    //public Button exportButton;
    public Camera captureCamera;
    //public Canvas[] captureCanvasArr;
    public Canvas canvas_ScreenShot;
    //public string savePath = "Screenshots";

    ScrollRect scrollRect;
    public RawImage imgToShow;
    GameObject sKFramework;
    Moudle2 module;

    public static bool isReady = false;
    void Start()
    {
        captureCamera.gameObject.SetActive(false);
        //foreach (var c in captureCanvasArr)
        //{
        //    c.SetActive(false);
        //}
        canvas_ScreenShot.gameObject.SetActive(false);
        // 设置导出按钮回调
        //exportButton.onClick.AddListener(ExportScrollViewAsImage);

        // 确保保存目录存在
        //if (!Directory.Exists(Application.persistentDataPath + "/" + savePath))
        //{
        //    Directory.CreateDirectory(Application.persistentDataPath + "/" + savePath);
        //}
        //uiCamera = GameObject.Find("SKFramework(Clone)").transform.Find("UI").Find("UI Camera").GetComponent<Camera>();
    }

    public void OnExportBtnClick()
    {
        ExportScrollViewAsImage(0, scrollRect);
    }

    //public Transform screenShotPanel_0;
    ScrollRect[] scrollRectArr = null;
    string[] viewNamesArr = null;


    float scaledWidth;
    float scaledHeight;
    public float exportPadding = 24f;   // 导出图片上下留白(px)

    // 准备scrollView
    // 截图链路改为协程：克隆必须留在本帧（原 View 随时可能被 Hide），
    // 但「量高度 / 改尺寸 / 拍照」延后到下一帧，等 Destroy、Canvas 与树形连线布局真正生效。
    private Coroutine exportRoutine;

    public void PerpaerScorllViews(Moudle2 _module)
    {
        if (exportRoutine != null) StopCoroutine(exportRoutine);
        isReady = false;
        // StartCoroutine 要求宿主 GameObject 处于 active，激活必须放在启动协程之前
        gameObject.SetActive(true);
        canvas_ScreenShot.gameObject.SetActive(true);
        exportRoutine = StartCoroutine(PerpaerScorllViewsRoutine(_module));
    }

    private IEnumerator PerpaerScorllViewsRoutine(Moudle2 _module)
    {
        module = _module;

        sKFramework = GameObject.Find("SKFramework(Clone)");
        Transform commonRoot = FindChild(sKFramework.transform, "COMMON");

        // 测试加(Clone)
        //viewNamesArr[0] = "Moudle2SellPlanView(Clone)";
        //viewNamesArr[1] = "Moudle2SellMonthPlanView(Clone)";
        //viewNamesArr[2] = "Moudle2WorkerTableView(Clone)";
        //viewNamesArr[3] = "Moudle2CostTableView(Clone)";
        //viewNamesArr[4] = "Moudle2SetPriceTableView(Clone)";
        //viewNamesArr[5] = "Moudle2EarnTableView(Clone)";
        //viewNamesArr[6] = "Moudle2EarnTableView1(Clone)";
        //viewNamesArr[7] = "Moudle2EarnTableView2(Clone)";

        // 总数 = 基本表+产品数量（一个产品一个 moudle2ProductMonthCostView）
        int totalLength = 9 + module.data.productsList.Count;
        scrollRectArr = new ScrollRect[totalLength];
        viewNamesArr = new string[totalLength];
        Moudle2Data.tableImgUrlsArr = new Texture2D[totalLength];

        // （制定市场营销计划）产品或服务名称列表
        viewNamesArr[0] = "Moudle2SellPlanView";

        // 招聘人员信息
        viewNamesArr[1] = "Moudle2WorkerTableView";
        // 组织架构图
        viewNamesArr[2] = "Moudle2WorkerArchitectureView";

        // 投资与月折旧额(投资成本表)
        viewNamesArr[3] = "Moudle2CostTableView";
        // 流动资金表
        viewNamesArr[4] = "Moudle2CostTableView1";
        // 购买并储存原材料和商品费用表（一个产品一个 moudle2ProductMonthCostView）
        for (int i = 0; i < module.data.productsList.Count; i++)
        {
            viewNamesArr[5 + i] = "Moudle2ProductMonthCostView_" + i;
        }

        // 产品定价表
        viewNamesArr[5 + module.data.productsList.Count] = "Moudle2SetPriceTableView";
        // 产品月销量数据
        viewNamesArr[6 + module.data.productsList.Count] = "Moudle2EarnTableView";
        // 销售成本表
        viewNamesArr[7 + module.data.productsList.Count] = "Moudle2EarnTableView1";
        // 现金流表
        viewNamesArr[8 + module.data.productsList.Count] = "Moudle2EarnTableView2";

        // 克隆产品列表scrollview
        for (int i = 0; i < viewNamesArr.Length; i++)
        {
            Debug.Log("PerpaerScorllViews() i:" + i);
            Transform view = FindChild(commonRoot, viewNamesArr[i]);
            if (view == null)
            {
                Debug.LogWarning("[ScrollViewExporter] 跳过未创建的 View: " + viewNamesArr[i] + "（该表不进报告，继续下一张）");
                continue;
            }
            // 克隆产品列表scrollview
            Debug.Log("view: " + view.name);
            GameObject scrollViewObj = FindChild(view, "Scroll View").gameObject.Instantiate();
            scrollViewObj.name = "scrollViewObj_" + view.name;

            // 产品定价表：与总览页一致，删掉「定价过程」两列，换 Tabel.png（1057 宽三列）。
            // 直接复用结果页的静态方法，保证导出图与结果页像素级一致。
            if (viewNamesArr[i] == "Moudle2SetPriceTableView")
                Moudle2ResultView.StripPricingProcessColumn(scrollViewObj);

            // 销售与成本计划表：汇总表数据已由 Moudle2EarnTableView1.OnInit 里的 FillSummaryTable
            // 从 SetTable 计算结果同步（正常流程和跳步都覆盖），这里不再用硬编码值覆盖，避免行映射错位。
            // if (viewNamesArr[i] == "Moudle2EarnTableView1")
            //     FillEarnTableFromData(scrollViewObj, module.data);

            // 先挂到 canvas 下再刷新布局（否则 rect 是克隆时的旧值）
            scrollViewObj.transform.SetParent(canvas_ScreenShot);
            scrollViewObj.transform.localPosition = Vector3.zero;
            scrollViewObj.transform.localScale = Vector3.one;

            // 关键修复：强制刷新布局，让 content 的 rect 反映真实内容大小
            // 否则 Instantiate 克隆后布局未重建，content 尺寸是旧值，导致截图底部裁切/左右留白
            Canvas.ForceUpdateCanvases();
            RectTransform contentRect = scrollViewObj.GetComponent<ScrollRect>().content.GetComponent<RectTransform>();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);

            // ===== B：延后一帧再量高度 =====
            // 组织架构图的节点/树形连线是运行时 Instantiate 出来的，ClearContent 里的 Destroy 要到帧末才生效，
            // 连线坐标也要等 Canvas.ForceUpdateCanvases() 才定型。同帧立刻量会量到「半成品」：
            // 日志里 painted 出现过 420 / 325 / 60 / 230，截图高度随之忽大忽小。
            // 克隆留在上面本帧完成（原 View 随时可能被 Hide），量高度与拍照放到下一帧。
            yield return null;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);

            // 获取Scroll View的宽高
            float s_width = scrollViewObj.GetComponent<RectTransform>().rect.width;
            float s_height = scrollViewObj.GetComponent<RectTransform>().rect.height;

            // ===== C：宽度改量 Graphics 外包框 =====
            // 原来的 c_width 取 sizeDelta.x / rect.width，但 Content 是拉伸锚定，
            // 这两个值永远等于 Viewport 宽(1400)，而表格真实宽度大于它 ——
            // 于是 Viewport 的 RectMask2D 把表格左右各切掉一列（改动前落盘的 table_3.png 也是这样）。
            Vector4 bounds = PaintedBounds(contentRect);
            float c_width = bounds.z - bounds.x;

            // 高度取「真正画出来的内容」：
            // 拉伸锚定 Content 的 sizeDelta 会虚高；固定高度 Content（定价表 605）又会在底部留一大块空白。
            // 两者取 min，再用 Graphics 外包框兜底，得到紧贴内容的截图高度。
            float measuredH = MeasuredHeight(contentRect);
            float paintedH = PaintedHeight(contentRect);
            // ===== A：组织架构图不再让 paintedH 压小高度 =====
            // 它的 Content 是纵向拉伸锚定（日志实测 rect.height=1044，而 SetWorkers 算出的
            // 真实 5 层总高只有 440），节点与连线又是运行时动态生成的，PaintedHeight 的
            // Graphics 外包框极不稳定。这里直接用 measuredH(=sizeDelta.y=440)，否则
            // Viewport / RenderTexture 高度不足，下面两层被 RectMask2D 裁掉，
            // 就是网页报告里「组织架构图没截全」。
            // 其余表保持原有 min() 收紧逻辑不变（那是专门用来消除表格底部空白的，不能动）。
            bool isArchitectureView = (viewNamesArr[i] == "Moudle2WorkerArchitectureView");
            // 12-08：销售与成本计划表 / 现金流量表是长表，PaintedHeight 会漏掉末行 Graphics
            // （Editor.log 实测 painted 比 measured 少 125 / 92.58，正好是末行高度），
            // min() 会把最后一行裁掉。这两张表改用 measuredH，其余表保持原有 min() 收紧逻辑。
            bool isLongEarnTable = (viewNamesArr[i] == "Moudle2EarnTableView1" ||
                                    viewNamesArr[i] == "Moudle2EarnTableView2");
            // 架构图：measuredH(440) 与外包框高取大，保证 5 层 + 树形连线都不被裁；
            // 两张长表：直接用 measuredH，末行不再被 paintedH 压掉；
            // 其余表保持原有 min() 收紧逻辑不变。
            float contentH = isArchitectureView
                ? Mathf.Max(measuredH, bounds.w - bounds.y)
                : isLongEarnTable
                    ? measuredH
                    : Mathf.Min(measuredH, paintedH);

            // 左右留 exportPadding 余量，内容不贴 RT 边缘
            scaledWidth = Mathf.Max(s_width, c_width) + exportPadding;
            scaledHeight = Mathf.Clamp(contentH + exportPadding, 80f, 4000f);

            Debug.Log($"i:{i} s=({s_width},{s_height}) measured={measuredH} painted={paintedH} arch={isArchitectureView} earn={isLongEarnTable} scaled=({scaledWidth},{scaledHeight})");

            // 设置Canvas的CanvasScaler
            canvas_ScreenShot.GetComponent<CanvasScaler>().referenceResolution = new Vector2(scaledWidth, scaledHeight);

            // 加到数组中
            scrollRectArr[i] = scrollViewObj.transform.GetComponent<ScrollRect>();

            // 拉长scrollview（使用大的高宽），以看到所有内容
            scrollRectArr[i].GetComponent<RectTransform>().sizeDelta = new Vector2(
                 scaledWidth, scaledHeight
                );

            // 关键修复：让 Viewport 覆盖整个 ScrollView 区域，否则 RectMask2D 遮罩会裁掉超出部分
            // viewport 通常是 anchor 拉伸的，正确做法是设 offsetMin/offsetMax = 0（跟随 ScrollView 大小）
            // 而不是设 sizeDelta（对 stretch 的 rect 无意义）
            RectTransform viewport = scrollRectArr[i].viewport;
            if (viewport != null)
            {
                viewport.offsetMin = Vector2.zero;
                viewport.offsetMax = Vector2.zero;

                // 截图克隆体专用：关掉 Viewport 遮罩，内容不再被 RectMask2D 裁切。
                // 顶层框被削掉一截、表格两端各切一列，都是 Viewport 比内容小造成的；
                // 光把画布算大不够，遮罩照样会切。只作用于克隆体，原 View / 结果页不受影响。
                RectMask2D rectMask = viewport.GetComponent<RectMask2D>();
                if (rectMask != null) rectMask.enabled = false;
                Mask mask = viewport.GetComponent<Mask>();
                if (mask != null) mask.enabled = false;
            }

            // 改完尺寸后先刷一次 Canvas，让 viewport / content 的新 rect 生效，再复位滚动位置，
            // 避免 ScrollRect 按旧 bounds 计算 anchoredPosition（组织架构图顶层框曾被削掉一半）。
            Canvas.ForceUpdateCanvases();

            // 复位到左上角，由 Unity 按 pivot 计算 Content 位置。
            // 旧代码硬编码 anchoredPosition.y = sizeDelta.y/2，会把 pivot=(0,1) 的内容
            // 整体顶出视口（组织架构图因此导出成全空白图片）。
            scrollRectArr[i].normalizedPosition = new Vector2(0f, 1f);

            // 禁止移动，防止因为太长，在打开canvas后进行了移动
            scrollRectArr[i].movementType = ScrollRect.MovementType.Clamped;

            // ===== B：再等一帧，让 ScrollRect.LateUpdate 按新 bounds 把 Content 摆正 =====
            // 否则 captureCamera.Render() 拍到的还是旧位置（顶层框被削 / 整张空白）。
            yield return null;
            Canvas.ForceUpdateCanvases();

            // 截图
            ExportScrollViewAsImage(i, scrollRectArr[i]);
            // 关闭scrollRect
            scrollRectArr[i].gameObject.SetActive(false);
        }


        // 截屏完成
        canvas_ScreenShot.gameObject.SetActive(false);
        // 准备好上传了
        isReady = true;
        exportRoutine = null;
    }


    Transform FindChild(Transform tf, string childName)
    {
        Debug.Log("FindChild() tf: " + tf.name);
        Debug.Log("FindChild() childName: " + childName);
        foreach (var temp in tf.GetComponentsInChildren<Transform>(true))
        {
            if (temp.name == childName)
            {
                return temp;
            }
        }

        Debug.LogWarning("[ScrollViewExporter] " + tf.name + "里没找到：" + childName);
        return null;
    }

    /// <summary>Content 高度：拉伸锚定的 Content 会虚高（rect.height = 视口高 + sizeDelta.y），这时取 sizeDelta.y</summary>
    private static float MeasuredHeight(RectTransform content)
    {
        if (content == null) return 0f;
        float rectH = content.rect.height;
        float sdY = content.sizeDelta.y;
        if (sdY > 1f && rectH > sdY + 1f) return sdY;
        return rectH;
    }

    /// <summary>
    /// 直接给导出克隆体里的「销售与成本计划表」填一套完整数值。
    /// 按 table 下的行顺序对应 SetTable() 的 0~10 行；合计列（第 12 格）写全年合计。
    /// 只在跳步 / 模拟数据导出时使用（正常流程下原 View 自己会算，不会走到这里覆盖真实数据）。
    /// </summary>
    private static void FillEarnTableFromData(GameObject clone, Moudle2Data d)
    {
        if (clone == null || d == null) return;
        Transform table = null;
        foreach (Transform t in clone.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Table") { table = t; break; }
        }
        if (table == null) return;

        double[] monthVal = {
            1400,                       // 0 含税销售收入
            0,                          // 1 增值税（季销售额不超 10 万）
            1400,                       // 2 销售净收入
            800,                        // 3 原材料/商品
            0,                          // 4 包装费
            d.selfSalaryYearly / 12,    // 5 经理工资
            5000,                       // 6 员工工资
            d.companyRent / 12,         // 7 租金
            d.promotionFeeYearly / 12,  // 8 促销费
            d.totalInsuranceMonthly,    // 9 保险费
            500                         // 10 其它
        };
        for (int r = 0; r < table.childCount && r < monthVal.Length; r++)
        {
            Transform row = table.GetChild(r);
            for (int c = 0; c < row.childCount && c < 13; c++)
            {
                Text t = row.GetChild(c).GetComponent<Text>();
                if (t == null) continue;
                t.text = ((c == 12) ? monthVal[r] * 12 : monthVal[r]).ToString("F2");
            }
        }
    }

    /// <summary>真正画出来的 Graphics 纵向外包框；跳过撑满的背景，避免量回虚高</summary>
    private static float PaintedHeight(RectTransform content)
    {
        if (content == null) return float.MaxValue;
        float rectH = content.rect.height;
        float top = float.MinValue, bottom = float.MaxValue;
        Vector3[] c = new Vector3[4];
        foreach (Graphic g in content.GetComponentsInChildren<Graphic>(true))
        {
            if (!g.gameObject.activeInHierarchy) continue;
            RectTransform rt = g.rectTransform;
            if (rt == content) continue;
            if (rectH > 1f && rt.rect.height >= rectH * 0.85f) continue;  // 跳过整块背景
            rt.GetWorldCorners(c);
            for (int k = 0; k < 4; k++)
            {
                float ly = content.InverseTransformPoint(c[k]).y;
                if (ly > top) top = ly;
                if (ly < bottom) bottom = ly;
            }
        }
        if (top == float.MinValue) return float.MaxValue;
        return Mathf.Max(top - bottom, 60f);
    }

    /// <summary>
    /// 真正画出来的 Graphics 在 Content 局部坐标下的外包框 (minX, minY, maxX, maxY)。
    /// 拉伸锚定 Content 的 sizeDelta / rect 都不等于内容真实尺寸：
    /// 纵向会虚高(1044 vs 440)，横向会永远等于 Viewport 宽(1400)而低估表格，
    /// 只有量外包框可靠。跳过撑满 Content 的整块背景，否则又量回虚高。
    /// </summary>
    private static Vector4 PaintedBounds(RectTransform content)
    {
        if (content == null) return Vector4.zero;
        float rectH = content.rect.height;
        float minX = float.MaxValue, minY = float.MaxValue;
        float maxX = float.MinValue, maxY = float.MinValue;
        Vector3[] c = new Vector3[4];
        foreach (Graphic g in content.GetComponentsInChildren<Graphic>(true))
        {
            if (!g.gameObject.activeInHierarchy) continue;
            RectTransform rt = g.rectTransform;
            if (rt == content) continue;
            if (rectH > 1f && rt.rect.height >= rectH * 0.85f) continue;  // 跳过整块背景
            rt.GetWorldCorners(c);
            for (int k = 0; k < 4; k++)
            {
                Vector2 p = content.InverseTransformPoint(c[k]);
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
            }
        }
        if (minX == float.MaxValue) return Vector4.zero;
        return new Vector4(minX, minY, maxX, maxY);
    }

    public RawImage resultImage;
    //List<Texture2D> textureToUploadLi = new List<Texture2D>();
    //static List<Texture2D> textureToReportLi = new List<Texture2D>();
    public void ExportScrollViewAsImage(int idx, ScrollRect scrollView)
    {
        Debug.Log("ExportScrollViewAsImage() idx: " + idx);
        Debug.Log("ExportScrollViewAsImage() scrollView: " + scrollView.gameObject.name);
        RenderTexture rt = new RenderTexture(
            (int)scaledWidth,
            (int)scaledHeight,
            0,
            RenderTextureFormat.ARGB32
        );

        // 设置相机渲染到RenderTexture
        Canvas.ForceUpdateCanvases();   // 改完尺寸/位置后同帧再刷一次，避免拍到旧布局
        captureCamera.targetTexture = rt;
        captureCamera.Render();

        // 转换RenderTexture为Texture2D
        Texture2D texture2D = new Texture2D(rt.width, rt.height, TextureFormat.ARGB32, false);
        RenderTexture.active = rt;
        texture2D.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        texture2D.Apply();

        Moudle2Data.tableImgUrlsArr[idx] = texture2D;

        // 预览
        GameObject newImg = Instantiate(canvas_ScreenShot.transform.Find("ResultImage").gameObject, canvas_ScreenShot.transform);
        
        newImg.GetComponent<RawImage>().texture = Moudle2Data.tableImgUrlsArr[idx];
        newImg.GetComponent<RectTransform>().sizeDelta
            = new Vector2(rt.width, rt.height);
        newImg.transform.localPosition = new Vector3(
            newImg.transform.localPosition.x, newImg.transform.localPosition.y + rt.height, newImg.transform.localPosition.z);

        newImg.name = "newImg_" + idx;

        newImg.SetActive(true);
        // 👉 关键修复：立即销毁RenderTexture
        captureCamera.targetTexture = null;
        RenderTexture.active = null;
        DestroyImmediate(rt); // 确保立即释放资源
    }

    //int curTexIdx = 0;
    //internal IEnumerator UploadImgesEnumerator()
    //{
    //    #region 图片上传
    //    // 上传图片
    //    Dictionary<int, string> urls = new Dictionary<int, string>();
    //    Communication.UploadImage(textureToUploadLi[curTexIdx], str =>
    //    {
    //        Newtonsoft.Json.Linq.JObject jObject = Newtonsoft.Json.Linq.JObject.Parse(str);
    //        Debug.Log("jObject: " + jObject);

    //        // 记录返回的图片链接
    //        //module.data.tableImgUrlsLi.Add(jObject["imageUrl"].ToString());

    //        curTexIdx++;
    //        if (curTexIdx < textureToUploadLi.Count)
    //        {
    //            StartCoroutine(UploadImgesEnumerator());
    //        }
    //        else
    //        {
    //            Debug.Log("所有表格截图上传完毕，准备写入报告并上传");
    //            // 截完之后，准备报告并上传
    //            //FindChild(sKFramework.transform, "Moudle2ResultView").GetComponent<Moudle2ResultView>().MockUploadReport();
    //            //Main.LabReport.DoReport();

    //            //sKFramework.SetActive(true);
    //            // 截图后，关闭相机
    //            captureCamera.gameObject.SetActive(false);
    //            //foreach (var c in captureCanvasArr)
    //            //{
    //            //    c.SetActive(false);
    //            //}
    //            canvas_ScreenShot.gameObject.SetActive(false);

    //            isReady = true;

    //            StopAllCoroutines();
    //        }
    //    });
    //    yield return null;
    //    #endregion
    //}
}