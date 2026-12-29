using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 麻醉瓶内果蝇的待机/偶发飞行动画（纯运行时程序化，不依赖 Animator）：
/// 大多数时间停落在锚点上、双翅收拢；每隔一段随机时间起飞，在瓶内沿弧线飞一小段再落回原处。
/// 翅膀由模型自带骨架节点 thorax_wing_left / thorax_wing_right 驱动。
/// </summary>
public class AnesthesiaFliesIdleFlight : MonoBehaviour
{
    [Header("瓶内空间（世界坐标）")]
    public Vector3 bottleCenter = new Vector3(-5.95f, 0.98f, -0.80f);
    public float floorY = 0.955f;
    public float ceilY = 0.998f;
    public float maxRadius = 0.042f;

    [Header("节奏（秒）")]
    public float firstFlightDelayMin = 4f;
    public float firstFlightDelayMax = 11f;
    public float restGapMin = 15f;
    public float restGapMax = 32f;
    public float flightDurationMin = 1.3f;
    public float flightDurationMax = 2.6f;
    public int randomSeed = 20261229;

    [Header("翅膀")]
    public float flapHz = 16f;
    public float flapAmpDeg = 46f;
    public float foldDeg = 82f;
    public float twitchGapMin = 6f;
    public float twitchGapMax = 14f;
    public float twitchAmpDeg = 22f;
    public float twitchDur = 0.22f;

    [Header("调试")]
    public bool logOnAwake = false;

    class Fly
    {
        public Transform root;
        public Transform wingL, wingR;
        public Quaternion wingLBase, wingRBase;          // 原始（展翅）局部旋转
        public Vector3 flapAxisLLocal, flapAxisRLocal;   // 扇翅轴（翅骨父空间）
        public Vector3 foldAxisLLocal, foldAxisRLocal;   // 收翅轴（世界 up 在父空间的方向）
        public float foldSignL, foldSignR;
        public Vector3 anchorPos;
        public Quaternion anchorRot;
        public Vector3 fwdLocal;                          // 头朝向在 root 局部空间的方向
        public Quaternion bodyBasis;                      // LookRotation(fwdLocal, dorsalLocal)
        public float restLeft;                            // 距下次起飞剩余秒数
        public float twitchLeft, twitchT = -1f;
        public bool flying;
        public float flyT, flyDur;
        public float a0, spin, rBase, yMid, yAmp, yPhase, seedPhase, flapPhase;
    }

    readonly List<Fly> _flies = new List<Fly>();
    bool _built;
    System.Random _rnd;

    float RandomRange(float a, float b)
    {
        if (_rnd == null) _rnd = new System.Random(randomSeed);
        return a + (float)_rnd.NextDouble() * (b - a);
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var r = FindDeep(t.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    static Vector3 BoundsCenter(Transform t)
    {
        var rs = t.GetComponentsInChildren<MeshRenderer>(true);
        bool init = false;
        Bounds b = new Bounds();
        foreach (var r in rs)
        {
            if (!r.gameObject.activeInHierarchy) continue;
            if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
        }
        return init ? b.center : t.position;
    }

    static float FoldSign(Vector3 dir, Vector3 back, Vector3 dorsal)
    {
        float cur = Vector3.Dot(dir, back);
        Vector3 dPlus = Quaternion.AngleAxis(15f, dorsal) * dir;
        return Vector3.Dot(dPlus, back) > cur ? 1f : -1f;
    }

    // -------- 构建（编辑器预览与运行时共用） --------
    public void EditorBuild()
    {
        _built = false;
        EnsureBuilt();
    }

    void EnsureBuilt()
    {
        if (_built) return;
        _built = true;
        _flies.Clear();
        _rnd = new System.Random(randomSeed);
        foreach (Transform c in transform)
        {
            if (c.name.IndexOf("Obs_DecimatedFly", System.StringComparison.Ordinal) < 0) continue;
            var wl = FindDeep(c, "thorax_wing_left");
            var wr = FindDeep(c, "thorax_wing_right");
            if (wl == null || wr == null) continue;

            var f = new Fly();
            f.root = c;
            f.wingL = wl;
            f.wingR = wr;
            f.wingLBase = wl.localRotation;
            f.wingRBase = wr.localRotation;

            Vector3 hingeL = wl.position, hingeR = wr.position;
            Vector3 tipL = BoundsCenter(wl), tipR = BoundsCenter(wr);
            Vector3 dirL = (tipL - hingeL).normalized;
            Vector3 dirR = (tipR - hingeR).normalized;

            // 背-腹轴（dorsal）：胸骨指向六足尖平均位置的反向，与当前姿态（站壁 / 站培养面）无关
            Vector3 dorsalW = Vector3.up;
            var thoraxB = FindDeep(c, "thorax");
            Vector3 tipSum = Vector3.zero;
            int tipN = 0;
            foreach (var tn in new[] { "tarsus_end_T1_left", "tarsus_end_T1_right", "tarsus_end_T2_left", "tarsus_end_T2_right", "tarsus_end_T3_left", "tarsus_end_T3_right" })
            {
                var tb = FindDeep(c, tn);
                if (tb != null) { tipSum += tb.position; tipN++; }
            }
            if (thoraxB != null && tipN > 0)
            {
                Vector3 d = thoraxB.position - tipSum / tipN;
                if (d.sqrMagnitude > 1e-10f) dorsalW = d.normalized;
            }

            // 头->尾方向（3D：站壁时躯干是竖直的，不能压平 y）
            var headB = FindDeep(c, "head");
            var abdB = FindDeep(c, "abdomen_4");
            Vector3 back = (abdB != null ? abdB.position : c.position) - (headB != null ? headB.position : hingeL);
            if (back.sqrMagnitude < 1e-10f) back = -dorsalW;
            back.Normalize();

            // 扇翅轴 = cross(翅展方向, 背向)；收翅轴 = 背向
            Vector3 axL = Vector3.Cross(dirL, dorsalW);
            if (axL.sqrMagnitude < 1e-6f) axL = Vector3.Cross(dirL, back);
            Vector3 axR = Vector3.Cross(dirR, dorsalW);
            if (axR.sqrMagnitude < 1e-6f) axR = Vector3.Cross(dirR, back);
            axL.Normalize();
            axR.Normalize();

            f.foldSignL = FoldSign(dirL, back, dorsalW);
            f.foldSignR = FoldSign(dirR, back, dorsalW);
            f.flapAxisLLocal = wl.parent.InverseTransformDirection(axL).normalized;
            f.flapAxisRLocal = wr.parent.InverseTransformDirection(axR).normalized;
            f.foldAxisLLocal = wl.parent.InverseTransformDirection(dorsalW).normalized;
            f.foldAxisRLocal = wr.parent.InverseTransformDirection(dorsalW).normalized;
            f.fwdLocal = c.InverseTransformDirection(-back);
            f.bodyBasis = Quaternion.LookRotation(f.fwdLocal, c.InverseTransformDirection(dorsalW));
            f.anchorPos = c.position;
            f.anchorRot = c.rotation;
            f.restLeft = RandomRange(firstFlightDelayMin, firstFlightDelayMax);
            f.twitchLeft = RandomRange(twitchGapMin, twitchGapMax);
            _flies.Add(f);
        }
        if (logOnAwake) Debug.Log("[AnesthesiaFliesIdleFlight] built " + _flies.Count + " flies");
    }

    void Awake()
    {
        EnsureBuilt();
        foreach (var f in _flies) if (!f.flying) ApplyRest(f);
    }

    // -------- 姿态 --------
    void SetWings(Fly f, float flapDeg, float foldAmountDeg)
    {
        // 轴都定义在翅骨的父空间（world up / 翅展轴），所以 fold / flap 必须乘在 base 的左边（先应用 base 再在父空间旋转）
        f.wingL.localRotation = Quaternion.AngleAxis(f.foldSignL * foldAmountDeg, f.foldAxisLLocal)
            * Quaternion.AngleAxis(flapDeg, f.flapAxisLLocal)
            * f.wingLBase;
        f.wingR.localRotation = Quaternion.AngleAxis(f.foldSignR * foldAmountDeg, f.foldAxisRLocal)
            * Quaternion.AngleAxis(flapDeg, f.flapAxisRLocal)
            * f.wingRBase;
    }

    void ApplyRest(Fly f)
    {
        f.root.position = f.anchorPos;
        f.root.rotation = f.anchorRot;
        SetWings(f, 0f, foldDeg);
    }

    Vector3 FlightPos(Fly f, float t01)
    {
        float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t01 / 0.20f))
                * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - t01) / 0.22f));
        float ang = f.a0 + f.spin * t01 * Mathf.PI * 2f;
        float r = f.rBase * (0.62f + 0.38f * Mathf.Sin(t01 * Mathf.PI * 2f * 1.15f + f.seedPhase));
        float y = f.yMid + f.yAmp * Mathf.Sin(t01 * Mathf.PI * 2f * 0.9f + f.yPhase);
        Vector3 pc = new Vector3(bottleCenter.x + Mathf.Cos(ang) * r, y, bottleCenter.z + Mathf.Sin(ang) * r);
        return Vector3.Lerp(f.anchorPos, pc, w);
    }

    void PoseFlight(Fly f, float t01)
    {
        float t = Mathf.Clamp01(t01);
        f.root.position = FlightPos(f, t);

        Vector3 p1 = FlightPos(f, Mathf.Clamp01(t + 0.03f));
        Vector3 p0 = FlightPos(f, Mathf.Clamp01(t - 0.03f));
        Vector3 v = p1 - p0;
        float w1 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.12f));
        float w2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - t) / 0.18f));
        float w = w1 * w2;
        Quaternion q = f.anchorRot;
        if (v.sqrMagnitude > 1e-12f)
        {
            Vector3 dir = v.normalized;
            Vector3 upHint = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.97f ? Vector3.forward : Vector3.up;
            Quaternion qf = Quaternion.LookRotation(dir, upHint) * Quaternion.Inverse(f.bodyBasis);
            q = Quaternion.Slerp(f.anchorRot, qf, w);
        }
        f.root.rotation = q;

        float fold = (1f - w1) * foldDeg;
        float flap = 0f;
        if (w > 0.01f)
            flap = flapAmpDeg * w * Mathf.Sin((f.flyT * flapHz + f.flapPhase) * Mathf.PI * 2f);
        SetWings(f, flap, fold);
    }

    void InitFlightParams(Fly f, float dur)
    {
        f.flyDur = dur;
        Vector3 rel = f.anchorPos - bottleCenter;
        rel.y = 0f;
        f.a0 = Mathf.Atan2(rel.z, rel.x) + RandomRange(-0.25f, 0.25f);
        f.spin = (Random.value < 0.5f ? -1f : 1f) * RandomRange(0.5f, 1.0f);
        f.rBase = Mathf.Clamp(rel.magnitude + 0.008f, 0.018f, maxRadius);
        f.yMid = Mathf.Lerp(floorY, ceilY, RandomRange(0.35f, 0.75f));
        f.yAmp = Mathf.Min(0.013f, (ceilY - floorY) * 0.28f);
        f.yPhase = RandomRange(0f, Mathf.PI * 2f);
        f.seedPhase = RandomRange(0f, Mathf.PI * 2f);
        f.flapPhase = RandomRange(0f, 0.2f);
    }

    void StartFlight(Fly f)
    {
        InitFlightParams(f, RandomRange(flightDurationMin, flightDurationMax));
        f.flying = true;
        f.flyT = 0f;
    }

    // -------- 运行时 --------
    void Update()
    {
        if (!Application.isPlaying) return;
        EnsureBuilt();
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        for (int i = 0; i < _flies.Count; i++)
        {
            var f = _flies[i];
            if (f.flying)
            {
                f.flyT += dt;
                float t01 = Mathf.Clamp01(f.flyT / f.flyDur);
                PoseFlight(f, t01);
                if (f.flyT >= f.flyDur)
                {
                    f.flying = false;
                    f.restLeft = RandomRange(restGapMin, restGapMax);
                    f.twitchLeft = RandomRange(twitchGapMin, twitchGapMax);
                    ApplyRest(f);
                }
                continue;
            }

            f.restLeft -= dt;
            if (f.twitchT >= 0f)
            {
                f.twitchT += dt;
                if (f.twitchT >= twitchDur)
                {
                    f.twitchT = -1f;
                    f.twitchLeft = RandomRange(twitchGapMin, twitchGapMax);
                    SetWings(f, 0f, foldDeg);
                }
                else
                {
                    float ph = f.twitchT / twitchDur;
                    float amp = twitchAmpDeg * Mathf.Sin(ph * Mathf.PI) * Mathf.Sin(ph * Mathf.PI * 4f);
                    SetWings(f, amp, foldDeg);
                }
            }
            else if (f.restLeft > 0f)
            {
                f.twitchLeft -= dt;
                if (f.twitchLeft <= 0f) f.twitchT = 0f;
            }

            if (f.restLeft <= 0f) StartFlight(f);
        }
    }

    // -------- 编辑器预览用 --------
    public void EditorPoseRest()
    {
        EnsureBuilt();
        foreach (var f in _flies) ApplyRest(f);
    }

    /// <summary>编辑器预览后：恢复为保存状态（锚点 + 原始展翅姿态），运行时由 Awake 收翅。</summary>
    public void EditorRestoreAuthored()
    {
        EnsureBuilt();
        foreach (var f in _flies)
        {
            f.root.position = f.anchorPos;
            f.root.rotation = f.anchorRot;
            f.wingL.localRotation = f.wingLBase;
            f.wingR.localRotation = f.wingRBase;
        }
    }

    public void EditorPoseOneFlight(int index, float t01, float flapPhaseOffset = 0f)
    {
        EnsureBuilt();
        for (int i = 0; i < _flies.Count; i++)
        {
            var f = _flies[i];
            if (i != index) { ApplyRest(f); continue; }
            if (f.flyDur <= 0f) InitFlightParams(f, 2.2f);
            f.flyT = t01 * f.flyDur + flapPhaseOffset / Mathf.Max(0.01f, flapHz);
            PoseFlight(f, t01);
        }
    }

    public void EditorPoseFlight(float t01, float flapPhaseOffset = 0f)
    {
        EnsureBuilt();
        foreach (var f in _flies)
        {
            if (f.flyDur <= 0f) InitFlightParams(f, 2.2f);
            f.flyT = t01 * f.flyDur + flapPhaseOffset / Mathf.Max(0.01f, flapHz);
            PoseFlight(f, t01);
        }
    }
}
