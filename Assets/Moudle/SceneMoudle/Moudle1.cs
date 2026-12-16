using SK.Framework;
using SK.Framework.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HighlightingSystem;
using WisdomTree.Xuxiaohao.Function;

public class Moudle1 : MoudleBase
{
    public Transform DragItems;
    public Transform PackItem;
    public Transform RayPlane;
    private GameObject Action1HighLightObj;
    private GuideArrowController guideArrows;   // 三维引导箭头（运行时生成，不写场景文件）
    private FirstPersonController fps;
    public Transform dragTf;  // 正在拖拽的物体（移动用）
    private Transform selectedObject; // 【新增】当前选中的物体（缩放用）

    // ===== 零件悬浮 / 选中外轮廓高亮 =====
    private Transform hoverPart;        // 鼠标悬浮、射线命中的第一个零件（根节点）
    private Transform selectedPart;     // 点一下选中并保持的零件
    private Highlighter hoverHighlighter;
    private Highlighter selectedHighlighter;
    private RaycastHit[] partHits;      // 每帧射线结果
    private Vector2 pressMousePos;
    private bool isDraggingPart;
    private static readonly Color HoverColor = new Color(0.25f, 0.85f, 1f, 1f);
    private static readonly Color SelectedColor = new Color(1f, 0.62f, 0.12f, 1f);
    // ===== 外轮廓描边（反向外壳）=====
    // Highlighting5.0 在本工程（WebGL + PostProcessLayer + 几十个子 mesh 的零件）里
    // cut/stencil 抠除不生效，会把「前轮」这类零件涂成整块实心。
    // 因此渲染改走不依赖后处理的几何描边，插件代码保留以便对比 / 切回。
    private Material hoverOutlineMat;
    private Material selectedOutlineMat;
    private readonly List<GameObject> outlineClones = new List<GameObject>();
    private const float OUTLINE_PIXELS = 3f;
    private const string OUTLINE_SHADER = "Custom/PartOutline";
    private const string OUTLINE_CLONE_NAME = "__PartOutline";
    private const float keyMoveSpeed = 1.5f;
    private const float minPartY = 0.3f;
    private const float maxPartY = 6f;

    // 背包 icon 正在拖出零件（由 Moudle1BackPackView.StartDrag/EndDrag 通知）。
    // 这类拖拽全程鼠标都在 UI 上，不能走「鼠标在 UI 上就 return」的分支，
    // 否则零件永远不会被 SetActive(true)，展台上就看不到模型。
    [HideInInspector] public bool isBackPackDragging;

    // ===== 拖拽抓取偏移 =====
    // 旧实现每帧直接 dragTf.position = hitInfo.point，起步那一帧零件会「跳」到鼠标的
    // 平面交点（pivot 又不在几何中心），视觉上就是抓不住、有偏移。
    // 现在起步时记录「零件位置 − 平面交点」，之后保持这个偏移，点哪抓哪、不跳变。
    private Transform lastDragTf;
    private Vector3 dragGrabOffset;
    private bool dragGrabOffsetReady;

    // 已放置的「零件根 ↔ 背包 icon 的 Sprite 名」。
    // 由背包 StartDrag 登记，供 3D 选中 / 右键收回时反查，避免按 ItemName
    // 反查时跨机型同名（多个机型都有「前轮」之类）串错 icon。
    private readonly Dictionary<Transform, string> placedSpriteByPart = new Dictionary<Transform, string>();


    protected override void Start()
    {
        SceneManager.sceneLoaded += LoadSceneAction;
        SceneManager.LoadScene("Moudle1Scene");


        Main.AudioControl.PlayAudio("Audio_260619/Module1/Moudle1GuidanceView");

        Main.UI.GetView<TopButtonView>().SetExitAction(ExitAction);
    }


    public void Action0(Action nextAction)
    {
        //Main.UI.ShowOrLoadView<Moudle1GuidanceView>().SetAction(null);
        Main.UI.ShowOrLoadView<Moudle1GuidanceView>().SetAction(delegate
        {
            Main.UI.UnloadView<Moudle1GuidanceView>();

            NextAction();
        });

    }


    void ExitAction()
    {
        SceneManager.LoadScene(0);
        Main.UI.UnloadAll();
        Main.UI.ShowOrLoadView<TopButtonView>(ViewLevel.POP);
        Main.UI.ShowOrLoadView<MenuView>();
        Main.MoudleControl.Clear();
    }

    void LoadSceneAction(Scene scene, LoadSceneMode mode)
    {
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action0));


        DragItems = GameObject.Find("DragItems").transform;
        PackItem = GameObject.Find("PackItem").transform;
        RayPlane = GameObject.Find("RayPlane").transform;

        HideAllPackItem();
        EnsureMeshColliders();   // 零件网格改挂贴合的 MeshCollider，禁用旧的大 BoxCollider

        // 只给「展台 (5)」的灯带加呼吸灯效果（吸引玩家点击）
        GameObject zt5 = GameObject.Find("展台 (5)");
        if (zt5 != null)
            BreathLight.AddToTarget(zt5);
        else
            Debug.LogWarning("未找到「展台 (5)」，无法添加呼吸灯");

        // 三维引导箭头：阶段 A 亮 5 个机型展台；背包有零件后只亮组装台；进入组装后全灭。
        // 全部运行时生成，不写 Moudle1Scene.unity，箭头不带 Collider、不进 PackItem/DragItems 树。
        guideArrows = GuideArrowController.Create(DragItems, zt5 != null ? zt5.transform : PackItem);

        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action1));
        actionTreeList.Add(new VirtualActionTree(actionTreeList.Count.ToString(), Action2));
        base.Start();

        fps = FindObjectOfType<FirstPersonController>();

        // 描边改走反向外壳，不再给相机挂 HighlightingRenderer（挂了也不会有输出，白跑一次 CommandBuffer）。
        // EnsureHighlightingRenderer();

        camRotPos = GameObject.Find("PackItemCameraPos").transform.position;
        // 轨道参数按目标机位一次性算全（含高度差），避免后续 SetRotate() 把相机拉回平视高度
        SyncOrbitFrom(camRotPos);

        SceneManager.sceneLoaded -= LoadSceneAction;
    }


    public void HideAllPackItem()
    {
        for (int num = 1; num <= 5; num++)
        {
            List<DragItem> dragItems = (List<DragItem>)Main.DataManager.Moudle1DragItem.GetFieldValue($"DragItem{num}");
            for (int i = 0; i < dragItems.Count; i++)
            {
                Transform tf = FindChild(PackItem, dragItems[i].ItemName);
                if (tf)
                {
                    // 不再在这里 AddComponent<BoxCollider>()：原来每次 Start 都往零件根上
                    // 叠加一个 1×1×1 的立方体，而网格全在有偏移的孙节点上，盒子完全不贴合。
                    // 精确碰撞统一由 EnsureMeshColliders() 构建。
                    tf.gameObject.SetActive(false);
                }
                else
                {
                    Debug.LogError($"DragItem{num} 的这个物体不存在于场景中:{dragItems[i].ItemName}");
                }
            }
        }
    }

    /// <summary>
    /// 给 PackItem 下每个网格挂贴合的 MeshCollider，代替旧的 1×1×1 大盒子。
    /// 只在运行时构建，不写进 Moudle1Scene.unity（场景由用户维护）。
    /// 只处理 PackItem：DragItems 是「点整台机器打开列表」，5 个整机盒子保留即可。
    /// </summary>
    void EnsureMeshColliders()
    {
        if (PackItem == null) return;

        int meshCount = 0, skinnedCount = 0, disabledBox = 0, keptBox = 0;

        // 1) 普通网格：MeshFilter 所在节点挂 MeshCollider，直接复用渲染用的 sharedMesh
        MeshFilter[] filters = PackItem.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filters.Length; i++)
        {
            MeshFilter mf = filters[i];
            if (mf == null || mf.name == OUTLINE_CLONE_NAME || mf.sharedMesh == null) continue;
            MeshCollider mc = mf.GetComponent<MeshCollider>();
            if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            meshCount++;
        }

        // 2) 蒙皮网格没有 MeshFilter，BakeMesh 烘成静态碰撞网格
        SkinnedMeshRenderer[] skins = PackItem.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        for (int i = 0; i < skins.Length; i++)
        {
            SkinnedMeshRenderer smr = skins[i];
            if (smr == null || smr.sharedMesh == null) continue;
            if (smr.GetComponent<MeshCollider>() != null) continue;
            Mesh baked = new Mesh();
            smr.BakeMesh(baked);
            MeshCollider mc = smr.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = baked;
            skinnedCount++;
        }

        // 3) 禁用零件范围内所有旧 BoxCollider。
        //    PackItem 根必须保留：Action1 里 PackItem.gameObject.SetClick(...) 靠这个
        //    collider 触发「进入下一步」。注意 EventTriggerListener 是 Action1 运行时
        //    才挂上的，此刻还不存在，不能拿它当判断依据，必须显式按根节点判断。
        //    DragItems 的 5 个整机根、AirWall、RayPlane 都不在 PackItem 树内，天然不动。
        BoxCollider[] boxes = PackItem.GetComponentsInChildren<BoxCollider>(true);
        for (int i = 0; i < boxes.Length; i++)
        {
            BoxCollider bc = boxes[i];
            if (bc == null) continue;
            if (bc.transform == PackItem || bc.GetComponent<EventTriggerListener>() != null)
            { keptBox++; continue; }
            bc.enabled = false;
            disabledBox++;
        }

        Debug.Log($"[Moudle1] MeshCollider 构建完成: {meshCount} 网格 + {skinnedCount} 蒙皮；禁用旧 BoxCollider {disabledBox} 个，保留 {keptBox} 个");
    }

    public Transform GetItem(Transform parent, string SpriteName)
    {
        for (int num = 1; num <= 5; num++)
        {
            List<DragItem> dragItems = (List<DragItem>)Main.DataManager.Moudle1DragItem.GetFieldValue($"DragItem{num}");
            DragItem item = dragItems.Find(delegate (DragItem temp)
            {
                return temp.Sprite == SpriteName;
            });
            if (item != null)
            {
                Transform tf = FindChild(parent, item.ItemName);
                if (tf)
                {
                    return tf;
                }
                else
                {
                    Debug.LogError($"DragItem{num} 的这个物体不存在于场景中:{item.ItemName}");
                    return null;
                }
            }
        }

        Debug.LogError($"这个像素图不存在于表中:{SpriteName}");
        return null;
    }

    public void Action1(Action nextAction)
    {
        Debug.Log("Action1()");
        // 阶段 A：只亮 5 个非组装展台
        if (guideArrows != null) guideArrows.ShowStageA();
        Main.UI.ShowOrLoadView<Moudle1BackPackView>().SetAction(delegate
        {
            Main.UI.ShowOrLoadView<Moudle1BackPackView>().ShowBottom(false);
        });
        Main.UI.GetView<Moudle1BackPackView>().Action1State();

        for (int i = 0; i < DragItems.childCount; i++)
        {
            int j = i;
            DragItems.GetChild(i).gameObject.SetClick(delegate
            {
                List<DragItem> dragList = (List<DragItem>)Main.DataManager.Moudle1DragItem.GetFieldValue($"DragItem{j + 1}");
                Main.UI.ShowOrLoadView<Moudle1BackPackView>().GetTable(dragList);
                Main.UI.ShowOrLoadView<Moudle1BackPackView>().ShowBottom(true);
            });
        }

        PackItem.gameObject.SetClick(delegate
        {
            NextAction();
            PackItem.gameObject.SetClick(null);
        });
        updateAction = null;
    }

    void Action2(Action nextAction)
    {
        Debug.Log("Action2()");
        // 已经点到组装台，引导任务完成，所有箭头消失
        if (guideArrows != null) guideArrows.HideAll();
        Main.UI.ShowOrLoadView<Moudle1BackPackView>().SetAction(ShowFinish);
        Main.UI.GetView<Moudle1BackPackView>().ShowBottom(true);

        Main.UI.GetView<Moudle1BackPackView>().SetBackAction(delegate
        {
            Debug.Log("Action2() SetBackAction()");
            Main.CameraControl.MoveCamera(fps.transform.Find("CamPos"), delegate
            {
                Main.UI.GetView<Moudle1BackPackView>().ShowBottom(false);
                BackAction();
                fps.enabled = true;
                // 退回 Action1 时背包里仍有零件，引导回到阶段 B（只亮组装台）
                if (guideArrows != null) guideArrows.ShowStageB();
            });
        });
        Main.UI.GetView<Moudle1BackPackView>().Action2State();

        fps.enabled = false;
        Main.CameraControl.MoveCamera(GameObject.Find("PackItemCameraPos").transform, delegate
        {
            // 方案②：动画结束后不再调用 SetRotate() 重设机位（会掉 2.2m 造成上下抖动），
            // 而是从相机当前实际机位反算轨道参数，相机原地不动；
            // 之后中键旋转 / 滚轮缩放再调用 SetRotate() 时，算出的第一个机位与当前完全重合。
            if (Camera.main != null)
                SyncOrbitFrom(Camera.main.transform.position);
        });


        isCanMove = true;
        updateAction = DragItem;
    }

    // 背包「拿取」到第一个零件时由 Moudle1BackPackView 通知：
    // 5 个机型展台箭头全部消失，只留组装台箭头提示下一步点哪里。
    public void OnBackPackHasItems()
    {
        if (guideArrows != null) guideArrows.ShowStageB();
    }

    private RaycastHit hitInfo;
    /// <summary>
    /// 平面的旋转角度 摄像机旋转角度与平面相差180度
    /// </summary>
    private float rotNum;
    /// <summary>
    /// 摄像机旋转位置 通过三角函数取得
    /// </summary>
    private Vector3 camRotPos;
    /// <summary>
    /// 摄像机围着物体旋转的半径
    /// </summary>
    private float radius;
    // 【新增】垂直旋转角度 (Pitch)，限制在 -80 到 80 度之间防止翻转
    private float verticalRotNum = 0f;
    private const float MIN_VERTICAL_ANGLE = -80f;
    private const float MAX_VERTICAL_ANGLE = 80f;
    // 【新增】缩放阈值参数
    [Header("Camera Zoom Settings")]
    public float minZoomRadius = 5f;   // 最近距离
    public float maxZoomRadius = 20f;  // 最远距离
    public float zoomSpeed = 5f;       // 缩放速度
    // 【新增】物体缩放相关参数
    [Header("Object Scale Settings")]
    public float minObjectScale = 0.3f;   // 最小缩放倍数
    public float maxObjectScale = 3.0f;   // 最大缩放倍数
    public float objectScaleSpeed = 0.2f; // 物体缩放速度

    // 记录选中物体的初始局部缩放比例，用于相对缩放或限制
    private Vector3 originalSelectedScale = Vector3.one;

    public bool isCanMove = true;
    void DragItem()
    {
        if (isCanMove == false) return;

        // 换了拖拽对象（含松手后 dragTf 置空、再次从背包拖出同一零件）就重算抓取偏移，
        // 避免沿用上一次的 offset 把零件甩到别处。
        if (dragTf != lastDragTf)
        {
            lastDragTf = dragTf;
            dragGrabOffsetReady = false;
        }

        // 3D 交互一律以「射线是否命中零件」为准，不再用 IsPointerOverGameObject() 拦截。
        // 上一版用该判定挡住左键 / 滚轮 / 悬浮，结果全屏透明 UI 或背包栏一出现，
        // 点空地取消不了选中（一直亮着）、滚轮缩放视角也失效。
        // UI 按钮的点击由 EventSystem 自己处理，与这里的 3D 选中互不冲突。

        // ----- 背包 icon 拖拽：单独走一条纯放置链路 -----
        // 拖拽起点和过程都在 UI 上，EventSystem.IsPointerOverGameObject() 会一直为真，
        // 且 GetMouseButtonDown 分支会重置 dragTf，两者都会打断零件激活。
        // 这里完全沿用改动前的原逻辑：按住左键 → 射线命中 RayPlane(layer 9) → 激活并摆放。
        if (isBackPackDragging)
        {
            if (!Input.GetMouseButton(0))
            {
                // 松手兜底：即使 EndDrag 未触发，也不会卡在背包拖拽状态。
                // 这里不 return，避免标记残留时吞掉同帧的中键 / 键盘输入。
                isBackPackDragging = false;
                dragTf = null;
            }
            else
            {
                if (dragTf != null && Camera.main != null &&
                    Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out hitInfo, 100, 1 << 9 | 0 << 0))
                {
                    // 必须先激活，否则 GetComponentsInChildren<Renderer>() 拿不到可见网格
                    if (!dragTf.gameObject.activeSelf)
                        dragTf.gameObject.SetActive(true);

                    if (!dragGrabOffsetReady)
                    {
                        // 零件是从背包里刚「变出来」的，没有可保持的抓取点，
                        // 因此让可见几何中心对齐鼠标，避免整体歪到一边。
                        dragGrabOffset = -CalcVisualCenterOffset(dragTf);
                        dragGrabOffsetReady = true;
                    }
                    dragTf.position = hitInfo.point + dragGrabOffset;
                }
                return;   // 真正拖拽中才独占这一帧
            }
        }

        // 每帧：取射线命中的第一个可操作零件 → 悬浮外轮廓（鼠标移开立即熄灭）
        UpdatePartHover();

        // ----- 滚轮：始终缩放视角（不再因为选中零件而改成缩放零件） -----
        float scrollWheel = Input.GetAxis("Mouse ScrollWheel");
        if (scrollWheel != 0)
        {
            radius -= scrollWheel * zoomSpeed;
            radius = Mathf.Clamp(radius, minZoomRadius, maxZoomRadius);
            SetRotate();
        }

        // ----- 右键：把整组零件收回背包（按下瞬间，指到就收，不要求先选中） -----
        // 与选中/描边共用同一条射线：只认 MeshCollider。命中后必须隐藏「零件根」，
        // 不能隐藏射到的那个叶子 mesh —— 前轮这类零件由几十个独立小 mesh 拼成，
        // 只隐藏叶子就会变成「放的时候是整体、右键只掉一小块」。
        if (Input.GetMouseButtonDown(1))
        {
            Transform hitLeaf;
            Transform root = RaycastPart(out hitLeaf);
            if (root != null) ReturnPartToBackPack(root);
        }

        // ----- 中键：按住拖动旋转相机（速度放慢一倍） -----
        if (Input.GetMouseButton(2))
        {
            rotNum += Input.GetAxis("Mouse X") * 7.5f;
            verticalRotNum -= Input.GetAxis("Mouse Y") * 7.5f;
            verticalRotNum = Mathf.Clamp(verticalRotNum, MIN_VERTICAL_ANGLE, MAX_VERTICAL_ANGLE);
            SetRotate();
        }

        // ----- 左键按下：点中零件才亮（橙色保持）；点空地立即取消高亮 -----
        if (Input.GetMouseButtonDown(0))
        {
            pressMousePos = new Vector2(Input.mousePosition.x, Input.mousePosition.y);
            isDraggingPart = false;
            dragGrabOffsetReady = false;   // 新一次按下，重新记录抓取偏移
            Transform hitPart = RaycastPart();
            if (hitPart != null)
            {
                SelectPart(hitPart);
                dragTf = hitPart;
            }
            else
            {
                SelectPart(null);   // 点空地取消选中高亮
                dragTf = null;
            }
        }

        // ----- Q/E 水平旋转、W/S 上下移动：作用于「保持选中」的零件 -----
        if (selectedPart != null)
        {
            float rotateSpeed = 90f;
            if (Input.GetKey(KeyCode.Q)) selectedPart.Rotate(Vector3.up, -rotateSpeed * Time.deltaTime, Space.World);
            if (Input.GetKey(KeyCode.E)) selectedPart.Rotate(Vector3.up,  rotateSpeed * Time.deltaTime, Space.World);
            if (Input.GetKey(KeyCode.W)) selectedPart.position += Vector3.up * keyMoveSpeed * Time.deltaTime;
            if (Input.GetKey(KeyCode.S)) selectedPart.position -= Vector3.up * keyMoveSpeed * Time.deltaTime;
            Vector3 p = selectedPart.position;
            p.y = Mathf.Clamp(p.y, minPartY, maxPartY);
            selectedPart.position = p;
        }

        // ----- 左键按住并移动：拖拽零件（平面吸附） -----
        if (dragTf != null && Input.GetMouseButton(0))
        {
            Vector2 cur = new Vector2(Input.mousePosition.x, Input.mousePosition.y);
            if (!isDraggingPart && (cur - pressMousePos).sqrMagnitude > 36f)
                isDraggingPart = true;

            if (isDraggingPart)
            {
                if (Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out hitInfo, 100, 1 << 9 | 0 << 0))
                {
                    if (!dragTf.gameObject.activeSelf)
                        dragTf.gameObject.SetActive(true);
                    if (!dragGrabOffsetReady)
                    {
                        // 起步这一帧保持零件与鼠标平面交点的相对位置：
                        // 代入后 position 仍等于原位置，零件原地不动、不会跳到鼠标点。
                        dragGrabOffset = dragTf.position - hitInfo.point;
                        dragGrabOffsetReady = true;
                    }
                    dragTf.position = hitInfo.point + dragGrabOffset;
                }
            }
        }

        if (Input.GetMouseButtonUp(0))
        {
            dragTf = null;          // 只结束拖拽，selectedPart 保持选中
            isDraggingPart = false;
        }
    }

    // 相机挂 HighlightingRenderer，否则 Highlighter 的描边不会渲染。
    // 插件默认预设模糊半径大、强度低，小零件会被糊成一整块实心；
    // 换成自带的 "Solid 2px" 细描边 + fillAlpha=0，保证只显示外轮廓、不填充物体内部。
    void EnsureHighlightingRenderer()
    {
        if (Camera.main == null) return;
        GameObject camGo = Camera.main.gameObject;
        HighlightingRenderer hr = camGo.GetComponent<HighlightingRenderer>();
        if (hr == null) hr = camGo.AddComponent<HighlightingRenderer>();
        StartCoroutine(SetupOutlinePreset(hr));
    }

    // 等插件 OnEnable 建好内部材质后再套预设，避免属性 setter 访问到空材质
    System.Collections.IEnumerator SetupOutlinePreset(HighlightingRenderer hr)
    {
        yield return null;
        if (hr == null || !hr.enabled) yield break;
        hr.fillAlpha = 0f;
        hr.LoadPreset("Solid 2px");
    }

    // 取射线命中的第一个「可操作零件」，并上溯到零件根节点。
    // 只认 MeshCollider：旧的 1×1×1 大 BoxCollider 一律不参与选中 / 描边 / 隐藏判定，
    // 否则点空地会被不贴合的盒子吃掉，「点空地取消高亮」永远不生效。
    Transform RaycastPart() { Transform leaf; return RaycastPart(out leaf); }

    // leaf = 实际命中的网格节点（右键隐藏用），返回值 = 上溯后的零件根
    Transform RaycastPart(out Transform leaf)
    {
        leaf = null;
        Transform found = null;
        float best = float.MaxValue;
        if (Camera.main != null)
        {
            partHits = Physics.RaycastAll(Camera.main.ScreenPointToRay(Input.mousePosition), 100f);
            for (int i = 0; i < partHits.Length; i++)
            {
                RaycastHit h = partHits[i];
                if (h.distance >= best) continue;
                if (!(h.collider is MeshCollider)) continue;
                Transform t = h.transform;
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                if (t == PackItem || t == DragItems) continue;
                if (t.name == OUTLINE_CLONE_NAME) continue;   // 描边外壳不参与命中
                if (!t.IsChildOf(PackItem) && !t.IsChildOf(DragItems)) continue;
                found = GetPartRoot(t);
                leaf = t;
                best = h.distance;
            }
        }
        return found;
    }

    void UpdatePartHover()
    {
        SetHover(RaycastPart());
    }

    // 背包把零件拖进场景时调用：清空残留的悬浮 / 选中高亮，做到「拖进去不自动亮」
    public void ClearPartHighlight()
    {
        SetHover(null);
        SelectPart(null);
    }

    // ===== 背包 icon ↔ 3D 零件状态同步 =====

    // 把整组零件收回背包：整个零件根隐藏 + 清 3D 描边与 icon 选中框 + icon 恢复原色。
    // 右键和运行时自检共用这一条真实代码路径，便于桥接验证。
    public void ReturnPartToBackPack(Transform root)
    {
        if (root == null) return;
        ClearPartHighlight();                 // 3D 描边、icon 橙色选中框一起清
        root.gameObject.SetActive(false);     // 整组零件一起消失
        if (dragTf == root || (dragTf != null && dragTf.IsChildOf(root))) dragTf = null;

        string sprite;
        if (placedSpriteByPart.TryGetValue(root, out sprite))
        {
            placedSpriteByPart.Remove(root);
            Moudle1BackPackView view = Main.UI.GetView<Moudle1BackPackView>();
            if (view != null) view.SetItemPlaced(sprite, false);   // icon 恢复原色、可再次拖出
        }
    }

    // 自检：按零件根名 / 背包 icon 名收回（桥接发不出真实右键事件）
    public void ReturnPartByName(string partName)
    {
        if (PackItem == null) return;
        foreach (Transform t in PackItem.GetComponentsInChildren<Transform>(true))
            if (t.name == partName) { ReturnPartToBackPack(t); return; }
    }

    public void ReturnPartBySprite(string spriteName)
    {
        Transform target = null;
        foreach (KeyValuePair<Transform, string> kv in placedSpriteByPart)
            if (kv.Value == spriteName) { target = kv.Key; break; }
        if (target != null) ReturnPartToBackPack(target);
    }

    public string ReportPlacedParts()
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (KeyValuePair<Transform, string> kv in placedSpriteByPart)
            sb.Append(kv.Value).Append("->").Append(kv.Key.name).Append("; ");
        return sb.ToString();
    }

    // 背包 icon 开始拖出时登记，供选中 / 收回时反查对应的 icon
    public void MarkPlaced(string spriteName, Transform part)
    {
        if (part == null || string.IsNullOrEmpty(spriteName)) return;
        placedSpriteByPart[part] = spriteName;
    }

    // 点背包 icon：选中 / 再点取消选中对应 3D 零件（3D 高亮与 icon 边框一起联动）
    public void SelectPartBySprite(string spriteName)
    {
        if (PackItem == null) return;
        Transform tf = GetItem(PackItem, spriteName);
        if (tf == null || !tf.gameObject.activeInHierarchy) { SelectPart(null); return; }
        SelectPart(selectedPart == tf ? null : tf);
    }

    // 3D 选中态变化 → 同步 icon 的橙色选中边框；取消选中则全部清除
    void SyncBackPackSelection(Transform part)
    {
        Moudle1BackPackView view = Main.UI.GetView<Moudle1BackPackView>();
        if (view == null) return;
        string sprite;
        view.SetItemSelected(part != null && placedSpriteByPart.TryGetValue(part, out sprite) ? sprite : null);
    }

    // 零件根 = 从命中网格往上「第一个已登记的零件根」。
    // 旧实现靠固定深度（parent.parent != PackItem 就停）猜零件根，
    // 对农用机（机型→零件，2 层）成立，但机器手臂是
    // 机型→机器手臂上部→B→C→C4→JQSB_ZDZ_5→网格（深 6+ 层），
    // 一路退到「机器手臂上部」，点 C4/C5/C3 全被并成一个根 → 拖一个整组一起动。
    // 现在不再猜深度：背包拖出时 MarkPlaced 登记的 dragTf 就是权威零件根，
    // 向上找第一个登记过的 Transform 即可，任意嵌套深度都正确。
    // 未登记的零件（场景原生、未经背包放置）保留旧的固定深度规则兜底。
    Transform GetPartRoot(Transform t)
    {
        if (t == null) return null;

        // 1) 权威：向上找第一个已登记的零件根（placedSpriteByPart 的键）。
        for (Transform p = t; p != null && p != PackItem && p != DragItems; p = p.parent)
        {
            if (placedSpriteByPart.ContainsKey(p))
                return p;
        }

        // 2) 兜底：旧规则（未登记的零件，维持原行为）。
        while (t != null && t.parent != null &&
               t.parent != PackItem && t.parent != DragItems &&
               t.parent.parent != PackItem && t.parent.parent != DragItems)
            t = t.parent;
        return t;
    }

    // 只读自检：验证「登记根优先」是否生效（桥接可调用，不改游戏状态）。
    // 对每个目标零件：临时登记 → 从其最深的 MeshCollider 叶子出发走 GetPartRoot →
    // 还原登记。修复后应输出 C4->C4; C5->C5; C3->C3（各自独立），
    // 退回旧逻辑则会全部输出 ->机器手臂上部（整组联动的 bug）。
    public string DebugVerifyPartRoots()
    {
        if (PackItem == null) return "no PackItem";
        string[] names = { "机器手臂上部C4", "机器手臂上部C5", "机器手臂上部C3" };
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (string n in names)
        {
            Transform root = null;
            foreach (Transform t in PackItem.GetComponentsInChildren<Transform>(true))
                if (t.name == n) { root = t; break; }
            if (root == null) { sb.Append(n).Append(":notfound; "); continue; }

            bool was = placedSpriteByPart.ContainsKey(root);
            string oldSprite = was ? placedSpriteByPart[root] : null;
            placedSpriteByPart[root] = n;   // 临时登记
            try
            {
                MeshCollider[] cols = root.GetComponentsInChildren<MeshCollider>(true);
                Transform leaf = cols.Length > 0 ? cols[cols.Length - 1].transform : root;
                Transform got = GetPartRoot(leaf);
                sb.Append(n).Append("->").Append(got == null ? "null" : got.name).Append("; ");
            }
            finally
            {
                if (was) placedSpriteByPart[root] = oldSprite;
                else placedSpriteByPart.Remove(root);
            }
        }
        return sb.ToString();
    }

    Highlighter GetHighlighter(Transform t)
    {
        Highlighter hl = t.GetComponent<Highlighter>();
        if (hl == null) hl = t.gameObject.AddComponent<Highlighter>();
        return hl;
    }

    void SetHover(Transform t)
    {
        if (hoverPart == t) return;
        hoverPart = t;
        RefreshHighlights();
    }

    void SelectPart(Transform t)
    {
        if (selectedPart == t) return;
        selectedPart = t;
        RefreshHighlights();
        SyncBackPackSelection(t);   // 选中/取消选中时，背包 icon 的橙色边框同步
    }

    // 零件「可见几何中心」相对 pivot 的世界偏移（合并所有 enabled Renderer 的 AABB）。
    // 只在背包 icon 拖出、零件刚激活时算一次：这些模型的 pivot 是 FBX 导入原点，
    // 网格全在偏移的子节点上（前轮实测偏 1.36 m），不摆正就会整体歪到一边。
    Vector3 CalcVisualCenterOffset(Transform root)
    {
        if (root == null) return Vector3.zero;
        Renderer[] rs = root.GetComponentsInChildren<Renderer>();
        bool has = false;
        Bounds b = new Bounds();
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null || !r.enabled || r.name == OUTLINE_CLONE_NAME || !r.gameObject.activeInHierarchy) continue;
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }
        return has ? b.center - root.position : Vector3.zero;
    }

    // 自检：报告某个零件的几何中心偏移（pivot → 可见几何中心）
    public Vector3 ReportCenterOffset(string partName)
    {
        if (PackItem == null) return Vector3.zero;
        foreach (Transform t in PackItem.GetComponentsInChildren<Transform>(true))
            if (t.name == partName) return CalcVisualCenterOffset(t);
        return Vector3.zero;
    }

    // ===== 开发自检（只读，不参与任何运行时逻辑）=====
    // 桥接无法模拟真实鼠标按下，用这个方法直接探射线：
    // 报告最近几个命中的碰撞体类型，以及按 RaycastPart 同款规则过滤后的零件根名。
    public string ProbeAt(float x, float y)
    {
        if (Camera.main == null) return "no camera";
        RaycastHit[] hits = Physics.RaycastAll(Camera.main.ScreenPointToRay(new Vector3(x, y, 0)), 100f);
        System.Array.Sort(hits, delegate (RaycastHit a, RaycastHit b) { return a.distance.CompareTo(b.distance); });
        string s = "screen=" + x.ToString("0") + "," + y.ToString("0") + " total=" + hits.Length + " | ";
        int shown = 0;
        for (int i = 0; i < hits.Length && shown < 5; i++)
        {
            Collider col = hits[i].collider;
            if (col == null) continue;
            Transform t = col.transform;
            bool valid = col is MeshCollider && t != PackItem && t != DragItems &&
                         (t.IsChildOf(PackItem) || t.IsChildOf(DragItems));
            s += col.GetType().Name + ":" + t.name +
                 (valid ? "->" + GetPartRoot(t).name : "(ignored)") + " | ";
            shown++;
        }
        return s;
    }

    // 朝某个零件的可见网格中心发射线（自动算出屏幕坐标）
    public string ProbePart(string partName)
    {
        if (Camera.main == null || PackItem == null) return "no camera / PackItem";
        Transform root = null;
        foreach (Transform t in PackItem.GetComponentsInChildren<Transform>(true))
            if (t.name == partName) { root = t; break; }
        if (root == null) return "not found: " + partName;
        Renderer[] rs = root.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return "no active renderer";
        Bounds b = rs[0].bounds;
        bool has = false;
        for (int i = 0; i < rs.Length; i++)
        {
            if (rs[i].name == OUTLINE_CLONE_NAME || !rs[i].enabled) continue;
            if (!has) { b = rs[i].bounds; has = true; }
            else b.Encapsulate(rs[i].bounds);
        }
        if (!has) return "no enabled renderer";
        Vector3 sp = Camera.main.WorldToScreenPoint(b.center);
        if (sp.z <= 0f) return "behind camera: " + sp;
        return ProbeAt(sp.x, sp.y);
    }

    // 按零件名激活并选中（背包点击零件、或运行时自检可直接调用）
    public void SelectPartByName(string partName)
    {
        if (PackItem == null) return;
        Transform target = null;
        foreach (Transform t in PackItem.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == partName) { target = t; break; }
        }
        if (target == null) { Debug.LogWarning("未找到零件: " + partName); return; }

        Transform p = target;
        while (p != null && p != PackItem) { p.gameObject.SetActive(true); p = p.parent; }
        foreach (Transform c in target.GetComponentsInChildren<Transform>(true))
            c.gameObject.SetActive(true);

        target.position = RayPlane.position + Vector3.up * 1.2f;
        SelectPart(target);
    }

    // 悬浮=青色外轮廓，已选中=橙色外轮廓；同一物体只显示选中色。
    // 这里用反向外壳描边，不用插件的 ConstantOnImmediate（会把多 mesh 零件涂成整块实心）。
    void RefreshHighlights()
    {
        // 兜底：关掉可能残留的插件高亮状态
        if (hoverHighlighter != null) hoverHighlighter.ConstantOffImmediate();
        if (selectedHighlighter != null) selectedHighlighter.ConstantOffImmediate();
        hoverHighlighter = null;
        selectedHighlighter = null;

        ClearOutlineClones();
        if (hoverPart != null && hoverPart != selectedPart)
            AddOutline(hoverPart, GetHoverOutlineMat());
        if (selectedPart != null)
            AddOutline(selectedPart, GetSelectedOutlineMat());
    }

    Material GetHoverOutlineMat()
    {
        if (hoverOutlineMat == null) hoverOutlineMat = CreateOutlineMaterial(HoverColor);
        return hoverOutlineMat;
    }

    Material GetSelectedOutlineMat()
    {
        if (selectedOutlineMat == null) selectedOutlineMat = CreateOutlineMaterial(SelectedColor);
        return selectedOutlineMat;
    }

    Material CreateOutlineMaterial(Color c)
    {
        Shader sh = Shader.Find(OUTLINE_SHADER);
        if (sh == null)
        {
            Debug.LogError("未找到描边 Shader: " + OUTLINE_SHADER);
            return null;
        }
        Material m = new Material(sh);
        m.SetColor("_OutlineColor", c);
        m.SetFloat("_OutlinePixels", OUTLINE_PIXELS);
        return m;
    }

    void ClearOutlineClones()
    {
        for (int i = 0; i < outlineClones.Count; i++)
        {
            GameObject go = outlineClones[i];
            if (go == null) continue;
            // Destroy 到帧末才生效，先立刻隐藏，避免同帧残留 / 被再次扫描到
            go.SetActive(false);
            Destroy(go);
        }
        outlineClones.Clear();
    }

    // 给零件下每个网格建一个「只画背面 + 法线外扩」的副本，
    // 由零件自身正面写下的深度遮住内部，只剩一圈外轮廓。
    void AddOutline(Transform root, Material mat)
    {
        if (root == null || mat == null) return;
        MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filters.Length; i++)
        {
            MeshFilter mf = filters[i];
            if (mf == null || mf.name == OUTLINE_CLONE_NAME || mf.sharedMesh == null) continue;
            Renderer src = mf.GetComponent<Renderer>();
            if (src == null || !src.enabled || !src.gameObject.activeInHierarchy) continue;

            GameObject clone = new GameObject(OUTLINE_CLONE_NAME);
            clone.transform.SetParent(mf.transform, false);
            clone.transform.localPosition = Vector3.zero;
            clone.transform.localRotation = Quaternion.identity;
            clone.transform.localScale = Vector3.one;

            MeshFilter cmf = clone.AddComponent<MeshFilter>();
            cmf.sharedMesh = mf.sharedMesh;
            MeshRenderer cmr = clone.AddComponent<MeshRenderer>();
            cmr.sharedMaterial = mat;
            cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cmr.receiveShadows = false;
            cmr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            cmr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            outlineClones.Add(clone);
        }
    }


    /// <summary>
    /// 由「相机实际机位」反算轨道参数：radius / rotNum / verticalRotNum。
    /// 只更新参数，不移动相机、不旋转 RayPlane —— 保证镜头动画终点不被覆盖。
    /// SetRotate() 用这组参数算出的机位与传入机位严格重合，因此不会再跳。
    /// </summary>
    void SyncOrbitFrom(Vector3 camPos)
    {
        if (RayPlane == null) return;
        Vector3 offset = camPos - RayPlane.position;
        float dist = offset.magnitude;
        if (dist < 0.001f) return;

        radius = dist;
        verticalRotNum = Mathf.Clamp(
            Mathf.Asin(Mathf.Clamp(offset.y / dist, -1f, 1f)) * Mathf.Rad2Deg,
            MIN_VERTICAL_ANGLE, MAX_VERTICAL_ANGLE);
        // SetRotate() 用 sin(rotNum) 求 X、cos(rotNum) 求 Z，故此处用 Atan2(x, z) 反解
        rotNum = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
        camRotPos = camPos;
    }

    void SetRotate()
    {
        //RayPlane.SetLocalEulerAnglesY(rotNum - 180);
        //Camera.main.transform.SetEulerAnglesY(rotNum - 180);
        //camRotPos.x = RayPlane.position.x + radius * Mathf.Sin(rotNum * Mathf.Deg2Rad);
        //camRotPos.z = RayPlane.position.z + radius * Mathf.Cos(rotNum * Mathf.Deg2Rad);
        //Camera.main.transform.position = camRotPos;

        // 1. 旋转平面 (保持原有逻辑，通常平面只随水平角度旋转，或者你也希望平面随垂直角度倾斜？通常平面只绕Y轴转)
        RayPlane.SetLocalEulerAnglesY(rotNum - 180);

        // 2. 计算相机位置
        // 将角度转换为弧度
        float radH = rotNum * Mathf.Deg2Rad;   // 水平弧度
        float radV = verticalRotNum * Mathf.Deg2Rad; // 垂直弧度

        // 计算当前高度下的水平旋转半径 (radius * cos(pitch))
        float horizontalRadius = radius * Mathf.Cos(radV);

        // 计算相机高度 (radius * sin(pitch)) + 中心点高度
        // 假设 RayPlane.position.y 是旋转中心的Y轴高度
        float heightOffset = radius * Mathf.Sin(radV);

        // 计算 X 和 Z 坐标
        camRotPos.x = RayPlane.position.x + horizontalRadius * Mathf.Sin(radH);
        camRotPos.z = RayPlane.position.z + horizontalRadius * Mathf.Cos(radH);

        // 计算 Y 坐标
        camRotPos.y = RayPlane.position.y + heightOffset;

        // 3. 应用相机位置和旋转
        Camera.main.transform.position = camRotPos;

        // 【重要】相机需要看向旋转中心 (RayPlane.position)
        Camera.main.transform.LookAt(RayPlane.position);

        // 如果之前的逻辑是强制设置相机的欧拉角而不是 LookAt，请保留原有逻辑，但通常轨道相机使用 LookAt 更稳定
        // 原有代码: Camera.main.transform.SetEulerAnglesY(rotNum - 180); 
        // 建议替换为 LookAt，因为垂直旋转后，单纯的 SetEulerAnglesY 会导致相机视角歪斜

    }

    /// <summary>
    /// 组装完成截图：此刻相机正对着组装台（PackItemCameraPos），把当前画面渲染到
    /// RenderTexture 再读成 Texture2D，先缓存在 LabReport 内存里，不立即上传。
    /// 等模块2完成统一生成报告时，由 AdjustReportModel 拼进 Content 走模块2同款上传链路。
    /// 不改任何 prefab / UI 尺寸；截图分辨率按屏幕比例、长边限 1024。
    /// </summary>
    public Texture2D CaptureAssemblyShot()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[Moudle1] CaptureAssemblyShot: no Camera.main");
            return null;
        }

        int w = Screen.width > 0 ? Screen.width : 1024;
        int h = Screen.height > 0 ? Screen.height : 768;
        const int maxSide = 1024;
        if (w > h)
        {
            h = Mathf.Max(1, Mathf.RoundToInt(h * (float)maxSide / w));
            w = maxSide;
        }
        else
        {
            w = Mathf.Max(1, Mathf.RoundToInt(w * (float)maxSide / h));
            h = maxSide;
        }

        RenderTexture rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
        RenderTexture prevTarget = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;
        try
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(w, h, TextureFormat.ARGB32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            return tex;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Moudle1] CaptureAssemblyShot failed: " + e.Message);
            return null;
        }
        finally
        {
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    void ShowFinish()
    {
        Main.UI.ShowOrLoadView<Moudle1FinishView>(ViewLevel.TOP).SetAction(delegate
        {
            // 先缓存组装截图（此时相机还对着组装台，NextAction 之后场景会被卸载）。
            Main.LabReport.SetModule1Shot(CaptureAssemblyShot());
            Main.LabReport.SetScore(0, $"所组装的物体:{Main.UI.GetView<Moudle1FinishView>().GetComponentInChildren<InputField>().text}");
            NextAction();
        });
    }

    protected override void EndExam()
    {
        base.EndExam();
        // Module1 走完（含组装完成提交）才置位；MenuView 据此放行 Module2。
        Main.LabReport.module1Completed = true;
        ExitAction();
    }
}