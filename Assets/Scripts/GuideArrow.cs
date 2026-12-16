using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 展厅三维引导箭头：全部运行时生成，不写入 Moudle1Scene.unity，也不改任何 prefab。
/// 阶段 A：5 个机型展台各一个；阶段 B：背包拿到零件后只留组装台一个；进入组装后全部隐藏。
/// 造型是短圆角箭头（高 0.80m / 宽 0.40m / 厚 0.12m）：杆端、肩部、尖端全部倒圆，
/// 没有锐利的尖角；比位置示意图里的细长箭头短约三分之一。
/// 机型箭头基准高度 2.75m；机器手臂 / 农用机 / 小挖掘机三个展台的模型较高，
/// 按 LiftFor() 分别抬高，让箭头尖端完全离开模型顶部（按用户截图实测标定），
/// 无人机箭头按用户反馈下移 0.25m。汽车、组装台保持 2.75m 不动。
/// 箭头对象不带任何 Collider，也不挂在 PackItem / DragItems 树下，
/// 因此不会干扰现有的 MeshCollider 点击、描边和右键收回逻辑。
/// </summary>
public class GuideArrowController : MonoBehaviour
{
    public const string SHADER_NAME = "Custom/GuideArrow";
    public static readonly Color ArrowColor = new Color(1f, 0.62f, 0.12f, 1f);

    const float HEIGHT = 0.80f;
    const float HALF_WIDTH = 0.20f;
    const float SHAFT_HALF_WIDTH = 0.065f;
    const float DEPTH = 0.12f;
    const float FLOAT_AMP = 0.10f;     // 上下浮动幅度
    const float FLOAT_PERIOD = 1.5f;   // 浮动周期（秒）
    const int CORNER_SEG = 6;          // 每个圆角的采样段数

    // 运行时可调（桥接自检用）：改完调用 RefreshPositions 立即生效。
    // 定稿值已写在这里，重启播放后保持一致。
    public float arrowY = 2.75f;       // 机型箭头基准高度（无人机、汽车保持不动）
    public float assemblyY = 2.75f;    // 组装台箭头高度（按用户要求保持不动）

    // 高度来自运行时截图逐档对比 + 用户三轮微调。最后一轮用户用红色箭头画出目标位置：
    // 机器手臂箭头再下移 0.60m（+0.35），无人机 / 空展台箭头再下移 1.45m（-1.70），
    // 两者的尖端都落在物体顶部上方约 0.3~0.4m；无人机展台离相机更远，同样的屏幕位移
    // 需要更大的世界坐标变化，所以两个数值不同。
    // 农用机 +2.75 / 小挖掘机 +2.75 保持，汽车、组装台保持基准 2.75m 不动。
    static float LiftFor(string label)
    {
        if (label.Contains("机器手臂")) return 0.35f;
        if (label.Contains("农用机")) return 2.75f;
        if (label.Contains("小挖掘机")) return 2.75f;
        if (label.Contains("无人机")) return -1.70f;
        return 0f;
    }

    class ArrowItem
    {
        public string label;
        public GameObject go;
        public Transform target;
        public Vector3 anchorXZ;       // 展台根节点的世界 XZ
        public Vector3 basePos;
        public float lift;             // 单个箭头的额外抬升（调试/微调用）
        public float phase;
        public bool assembly;
    }

    readonly List<ArrowItem> arrows = new List<ArrowItem>();
    Material material;
    Mesh shaftMesh;
    Mesh headMesh;
    Transform cam;
    string stage = "hidden";

    public static GuideArrowController Create(Transform dragItems, Transform assemblyStand)
    {
        GameObject root = new GameObject("GuideArrows");
        GuideArrowController c = root.AddComponent<GuideArrowController>();
        c.Init(dragItems, assemblyStand);
        return c;
    }

    void Init(Transform dragItems, Transform assemblyStand)
    {
        Shader sh = Shader.Find(SHADER_NAME);
        if (sh == null)
        {
            Debug.LogError("[GuideArrow] 找不到 shader " + SHADER_NAME);
            return;
        }
        material = new Material(sh);
        material.color = ArrowColor;

        // 杆：圆角矩形（胶囊感），上到 y=0.40，下探到 y=-0.14 与箭头头部重叠。
        shaftMesh = BuildExtrudedMesh(RoundPolygon(new Vector2[] {
            new Vector2(-SHAFT_HALF_WIDTH,  0.40f), new Vector2(SHAFT_HALF_WIDTH,  0.40f),
            new Vector2( SHAFT_HALF_WIDTH, -0.14f), new Vector2(-SHAFT_HALF_WIDTH, -0.14f)
        }, 0.065f, CORNER_SEG), DEPTH * 0.5f);

        // 头：圆角三角形，肩宽 0.40，尖端 y=-0.40。三个角都倒圆，尖端是钝圆不是尖刺。
        // 厚度略薄 0.002m，让杆盖住重叠区，避免同深度闪烁。
        headMesh = BuildExtrudedMesh(RoundPolygon(new Vector2[] {
            new Vector2(-HALF_WIDTH, 0.02f), new Vector2(HALF_WIDTH, 0.02f), new Vector2(0f, -0.40f)
        }, 0.09f, CORNER_SEG), DEPTH * 0.5f - 0.002f);

        if (dragItems != null)
        {
            for (int i = 0; i < dragItems.childCount; i++)
            {
                Transform t = dragItems.GetChild(i);
                Bounds b;
                if (!CalcBounds(t, out b)) continue;
                AddArrow(t.name, t, false, i);
            }
        }
        if (assemblyStand != null)
        {
            Bounds b;
            if (CalcBounds(assemblyStand, out b))
                AddArrow("组装台", assemblyStand, true, 5);
        }

        RefreshPositions();
        HideAll();
        Debug.Log("[GuideArrow] 生成 " + arrows.Count + " 个箭头，机型高度 " + arrowY.ToString("0.00")
                  + "m / 组装台高度 " + assemblyY.ToString("0.00") + "m");
    }

    // XZ 取展台 / 机型根节点坐标（就是展台中心）。不能用包围盒中心：
    // 农用机、小挖掘机有伸向前方的长臂，会把包围盒中心往前拉 1m 多，
    // 箭头就会飘到机器前面、盖在机身上。Y 由 arrowY / assemblyY 统一决定。
    Vector3 Anchor(Transform t)
    {
        return new Vector3(t.position.x, 0f, t.position.z);
    }

    Vector3 PosOf(ArrowItem a)
    {
        float y = (a.assembly ? assemblyY : arrowY) + a.lift;
        return new Vector3(a.anchorXZ.x, y, a.anchorXZ.z);
    }

    void AddArrow(string label, Transform target, bool assembly, int index)
    {
        GameObject go = new GameObject("GuideArrow_" + label);
        go.transform.SetParent(transform, false);
        // 组装台离入场相机最远，只有阶段 B 会显示它，单独放大保证屏幕上仍然醒目。
        if (assembly) go.transform.localScale = Vector3.one * 2f;
        AddPiece(go.transform, "Shaft", shaftMesh);
        AddPiece(go.transform, "Head", headMesh);
        ArrowItem a = new ArrowItem
        {
            label = label,
            go = go,
            target = target,
            anchorXZ = Anchor(target),
            phase = index * 0.7f,
            assembly = assembly,
            lift = assembly ? 0f : LiftFor(label)
        };
        a.basePos = PosOf(a);
        go.transform.position = a.basePos;
        arrows.Add(a);
    }

    void AddPiece(Transform parent, string pieceName, Mesh mesh)
    {
        GameObject p = new GameObject(pieceName, typeof(MeshFilter), typeof(MeshRenderer));
        p.transform.SetParent(parent, false);
        p.GetComponent<MeshFilter>().sharedMesh = mesh;
        p.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    // ===== 三个阶段 =====
    public void ShowStageA() { stage = "A"; Apply(); }
    public void ShowStageB() { stage = "B"; Apply(); }
    public void HideAll()    { stage = "hidden"; Apply(); }

    void Apply()
    {
        for (int i = 0; i < arrows.Count; i++)
        {
            ArrowItem a = arrows[i];
            bool on = stage == "A" ? !a.assembly : (stage == "B" && a.assembly);
            a.go.SetActive(on);
        }
    }

    void LateUpdate()
    {
        if (stage == "hidden" || material == null) return;
        if (cam == null && Camera.main != null) cam = Camera.main.transform;

        float t = Time.time;
        float w = Mathf.PI * 2f / FLOAT_PERIOD;
        for (int i = 0; i < arrows.Count; i++)
        {
            ArrowItem a = arrows[i];
            if (!a.go.activeSelf) continue;
            a.go.transform.position = a.basePos + Vector3.up * (Mathf.Sin(t * w + a.phase) * FLOAT_AMP);
            if (cam != null)
            {
                // 只绕 Y 轴朝向相机：任何水平视角看到的都是箭头正面，同时始终保持竖直朝下。
                Vector3 toCam = cam.position - a.go.transform.position;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.0001f)
                    a.go.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
            }
        }

        // 轻微明暗呼吸（不透明材质，避免杆与头重叠处半透明叠加出现色块）
        float pulse = 0.92f + 0.08f * (0.5f + 0.5f * Mathf.Sin(t * w));
        material.color = new Color(ArrowColor.r * pulse, ArrowColor.g * pulse, ArrowColor.b * pulse, 1f);
    }

    // ===== 几何 =====

    // 合并目标下所有可见 Renderer 的包围盒，XZ 取几何中心。Y 不参与定位，只打日志供排查。
    static bool CalcBounds(Transform root, out Bounds b)
    {
        b = new Bounds();
        Renderer[] rs = root.GetComponentsInChildren<Renderer>();
        bool has = false;
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }
        if (has)
            Debug.Log("[GuideArrow] " + root.name + " maxY=" + b.max.y.ToString("0.00") + " center=" + b.center.ToString("0.00"));
        return has;
    }

    // 把多边形的每个角用二次贝塞尔倒圆，返回光滑轮廓点。
    static Vector2[] RoundPolygon(Vector2[] p, float radius, int seg)
    {
        List<Vector2> result = new List<Vector2>();
        int n = p.Length;
        for (int i = 0; i < n; i++)
        {
            Vector2 prev = p[(i - 1 + n) % n];
            Vector2 cur = p[i];
            Vector2 next = p[(i + 1) % n];
            Vector2 d1 = prev - cur;
            Vector2 d2 = next - cur;
            float r = Mathf.Min(radius, d1.magnitude * 0.45f, d2.magnitude * 0.45f);
            Vector2 a = cur + d1.normalized * r;
            Vector2 c = cur + d2.normalized * r;
            for (int s = 0; s <= seg; s++)
            {
                float t = (float)s / seg;
                float u = 1f - t;
                result.Add(u * u * a + 2f * u * t * cur + t * t * c);
            }
        }
        return result.ToArray();
    }

    // 凸多边形沿 Z 挤出成有厚度的网格（正反面 + 侧壁），shader 为 Cull Off，不依赖绕序。
    static Mesh BuildExtrudedMesh(Vector2[] poly, float halfDepth)
    {
        int n = poly.Length;
        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();

        for (int i = 0; i < n; i++) verts.Add(new Vector3(poly[i].x, poly[i].y, halfDepth));
        for (int i = 0; i < n; i++) verts.Add(new Vector3(poly[i].x, poly[i].y, -halfDepth));
        for (int i = 1; i < n - 1; i++)
        {
            tris.Add(0); tris.Add(i); tris.Add(i + 1);
            tris.Add(n); tris.Add(n + i + 1); tris.Add(n + i);
        }
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            int b = verts.Count;
            verts.Add(new Vector3(poly[i].x, poly[i].y, halfDepth));
            verts.Add(new Vector3(poly[i].x, poly[i].y, -halfDepth));
            verts.Add(new Vector3(poly[j].x, poly[j].y, -halfDepth));
            verts.Add(new Vector3(poly[j].x, poly[j].y, halfDepth));
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
        }

        Mesh m = new Mesh();
        m.name = "GuideArrowPiece";
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        Vector3[] normals = new Vector3[verts.Count];
        for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.forward;
        m.SetNormals(new List<Vector3>(normals));
        m.RecalculateBounds();
        return m;
    }

    // ===== 开发自检（桥接调用，不影响正式流程）=====

    // 改完高度 / 单个 lift 后重算所有箭头位置，运行时即时生效，便于用截图对比选值。
    public void RefreshPositions()
    {
        for (int i = 0; i < arrows.Count; i++)
        {
            ArrowItem a = arrows[i];
            a.basePos = PosOf(a);
            a.go.transform.position = a.basePos;
        }
    }

    public void SetArrowHeight(float y)
    {
        arrowY = y;
        RefreshPositions();
        Debug.Log("[GuideArrow] 机型箭头高度改为 " + arrowY.ToString("0.00") + "m");
    }

    public void SetLift(string label, float lift)
    {
        for (int i = 0; i < arrows.Count; i++)
            if (arrows[i].label == label) arrows[i].lift = lift;
        RefreshPositions();
        Debug.Log("[GuideArrow] " + label + " 额外抬升 " + lift.ToString("0.00") + "m");
    }

    // 输出每个箭头的屏幕像素坐标（左上角为原点，按当前 Game 分辨率），
    // 用来把运行时箭头和用户截图里的橙色箭头一一对应。
    public string ReportScreenPositions()
    {
        Camera c = Camera.main;
        int h = c != null ? c.pixelHeight : 1080;
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("stage=").Append(stage).Append("; arrowY=").Append(arrowY.ToString("0.00"))
          .Append("; res=").Append(c != null ? c.pixelWidth : 0).Append("x").Append(h).Append("; ");
        for (int i = 0; i < arrows.Count; i++)
        {
            ArrowItem a = arrows[i];
            Vector3 sp = c != null ? c.WorldToScreenPoint(a.basePos) : Vector3.zero;
            sb.Append(a.label).Append(a.assembly ? "(组装)" : "(机型)")
              .Append(":world").Append(a.basePos.ToString("0.00"))
              .Append(" screen(").Append(sp.x.ToString("0")).Append(",").Append((h - sp.y).ToString("0")).Append(")")
              .Append(" lift=").Append(a.lift.ToString("0.00"))
              .Append(a.go.activeSelf ? " ON" : " off").Append("; ");
        }
        return sb.ToString();
    }

    // 输出每个展台模型的高度分布，以及从展台向上打到的天花板高度，
    // 用来判断箭头抬到多高才会既离开模型、又不穿吊顶。
    public string ReportTops()
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < arrows.Count; i++)
        {
            ArrowItem a = arrows[i];
            List<float> ys = new List<float>();
            Renderer[] rs = a.target != null ? a.target.GetComponentsInChildren<Renderer>() : new Renderer[0];
            for (int j = 0; j < rs.Length; j++)
                if (rs[j] != null && rs[j].enabled && rs[j].gameObject.activeInHierarchy)
                    ys.Add(rs[j].bounds.max.y);
            ys.Sort();
            float max = ys.Count > 0 ? ys[ys.Count - 1] : 0f;
            float p85 = ys.Count > 0 ? ys[Mathf.Min(ys.Count - 1, (int)(ys.Count * 0.85f))] : 0f;
            float p50 = ys.Count > 0 ? ys[ys.Count / 2] : 0f;
            sb.Append(a.label).Append(":top max=").Append(max.ToString("0.00"))
              .Append(" p85=").Append(p85.ToString("0.00"))
              .Append(" p50=").Append(p50.ToString("0.00")).Append("; ");
        }
        if (arrows.Count > 0)
        {
            Vector3 o = arrows[0].anchorXZ + Vector3.up * 0.5f;
            RaycastHit[] hits = Physics.RaycastAll(o, Vector3.up, 12f);
            sb.Append("CEILING: ");
            for (int i = 0; i < hits.Length && i < 8; i++)
                sb.Append(hits[i].collider.name).Append("@").Append(hits[i].point.y.ToString("0.00")).Append(" ");
        }
        return sb.ToString();
    }

    // 一次返回当前阶段、每个箭头的世界坐标和显隐状态，供桥接验证。
    public string ReportGuideArrows()
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("stage=").Append(stage).Append("; count=").Append(arrows.Count).Append("; ");
        for (int i = 0; i < arrows.Count; i++)
        {
            ArrowItem a = arrows[i];
            sb.Append(a.label).Append(a.assembly ? "(组装)" : "(机型)")
              .Append(":").Append(a.basePos.ToString("0.00"))
              .Append(a.go.activeSelf ? " ON" : " off").Append("; ");
        }
        return sb.ToString();
    }
}
