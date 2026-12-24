using SK.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>高精度果蝇预览场景控制器：模型左右切换 / 动画切换 / 暂停 / 自动旋转，并支持键盘快捷键。</summary>
public class FruitFlyViewerView : MonoBehaviour
{
    public Animator animator;
    public FruitFlyOrbitCamera orbit;

    // 10 个高精度性状模型（glTFast 导入的 GLB prefab）
    public GameObject[] modelPrefabs;
    public string[] modelLabels;
    public Transform modelHost;
    public Button btnPrevModel;
    public Button btnNextModel;
    public TMP_Text labelModelName;
    public Button[] traitButtons;   // 底部性状表 10 个格子，顺序对应 modelPrefabs

    public Button btnIdle;
    public Button btnWalk;
    public Button btnWingbeat;
    public Button btnPause;
    public Button btnAutoRotate;

    public TMP_Text labelIdle;
    public TMP_Text labelWalk;
    public TMP_Text labelWingbeat;
    public TMP_Text labelPause;
    public TMP_Text labelAutoRotate;
    public TMP_Text statusText;

    public string[] stateNames = { "Idle", "Walk", "Wingbeat" };
    public string[] stateLabels = { "待机", "行走", "振翅" };

    static readonly Color BtnNormal = new Color32(0x2A, 0x33, 0x41, 255);
    static readonly Color BtnActive = new Color32(0x3D, 0x8B, 0xFF, 255);
    static readonly Color TextNormal = new Color32(0xE6, 0xEC, 0xF5, 255);
    static readonly Color TextActive = Color.white;

    int current = 0;
    int modelIndex = 0;
    bool paused = false;
    GameObject currentModel;

    void Start()
    {
        HideLegacyStartupUI();
        if (btnIdle != null) btnIdle.onClick.AddListener(() => PlayState(0));
        if (btnWalk != null) btnWalk.onClick.AddListener(() => PlayState(1));
        if (btnWingbeat != null) btnWingbeat.onClick.AddListener(() => PlayState(2));
        if (btnPause != null) btnPause.onClick.AddListener(TogglePause);
        if (btnAutoRotate != null) btnAutoRotate.onClick.AddListener(ToggleAutoRotate);
        if (btnPrevModel != null) btnPrevModel.onClick.AddListener(() => ShowModel(modelIndex - 1));
        if (btnNextModel != null) btnNextModel.onClick.AddListener(() => ShowModel(modelIndex + 1));
        // 底部性状表 10 个格子：Editor 阶段的监听器不会序列化，必须在运行时绑定
        if (traitButtons != null)
        {
            for (int i = 0; i < traitButtons.Length; i++)
            {
                var tb = traitButtons[i];
                if (tb == null) continue;
                int idx = i;
                tb.onClick.AddListener(() => ShowModel(idx));
            }
        }
        // 清理 Editor 构建时留在场景里的预览实例，避免与运行时实例叠加
        var host0 = modelHost != null ? modelHost : transform;
        var old = new System.Collections.Generic.List<GameObject>();
        for (int i = 0; i < host0.childCount; i++)
        {
            var ch = host0.GetChild(i);
            if (ch != null && ch.name.StartsWith("FruitFly_")) old.Add(ch.gameObject);
        }
        foreach (var o in old) Destroy(o);
        currentModel = null;
        ShowModel(0);
        PlayState(0);
        RefreshAutoRotateLabel();
    }

    /// <summary>
    /// 工程 SKFramework 的 Main.Init() 是 [RuntimeInitializeOnLoadMethod]，在任意场景都会自动
    /// 实例化并显示旧版入口 MainView（"大学生创新创业 · 开始实验"）。预览场景不需要它，
    /// 进入时立刻隐藏并卸载，否则旧全屏 UI 会盖住 3D 模型画面。
    /// </summary>
    static void HideLegacyStartupUI()
    {
        var ui = Main.UI;
        if (ui == null) return;
        var main = ui.GetView<MainView>();
        if (main != null) main.gameObject.SetActive(false);
        ui.UnloadView<MainView>(true);
        var top = ui.GetView<TopButtonView>();
        if (top != null) top.gameObject.SetActive(false);
        ui.UnloadView<TopButtonView>(true);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) PlayState(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) PlayState(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) PlayState(2);
        if (Input.GetKeyDown(KeyCode.Space)) TogglePause();
        if (Input.GetKeyDown(KeyCode.A)) ToggleAutoRotate();
        if (Input.GetKeyDown(KeyCode.R) && orbit != null) orbit.ResetView();
        if (Input.GetKeyDown(KeyCode.LeftArrow)) ShowModel(modelIndex - 1);
        if (Input.GetKeyDown(KeyCode.RightArrow)) ShowModel(modelIndex + 1);
        if (Input.GetKeyDown(KeyCode.Q)) ShowModel(modelIndex - 1);
        if (Input.GetKeyDown(KeyCode.E)) ShowModel(modelIndex + 1);
    }

    public int ModelCount { get { return modelPrefabs == null ? 0 : modelPrefabs.Length; } }

    public void ShowModel(int index)
    {
        int n = ModelCount;
        if (n == 0) return;
        modelIndex = ((index % n) + n) % n;
        var prefab = modelPrefabs[modelIndex];
        if (prefab == null) return;

        if (currentModel != null)
        {
            Destroy(currentModel);
            currentModel = null;
        }
        var host = modelHost != null ? modelHost : transform;
        var inst = Instantiate(prefab, host);
        inst.name = "FruitFly_" + modelIndex;
        var tr = inst.transform;
        tr.localPosition = Vector3.zero;
        tr.localRotation = Quaternion.identity;
        tr.localScale = Vector3.one;

        // 归一化：包围盒最大边 = 2.6，中心归零
        Bounds b = new Bounds();
        bool has = false;
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }
        if (has)
        {
            float maxDim = Mathf.Max(b.size.x, b.size.y, b.size.z);
            float scale = 2.6f / Mathf.Max(0.0001f, maxDim);
            tr.localScale = Vector3.one * scale;
            tr.localPosition = -b.center * scale;
        }
        currentModel = inst;

        // 新模型无骨骼，动画按钮对静态高精度 GLB 不适用，保持 UI 清晰
        animator = inst.GetComponentInChildren<Animator>(true);
        if (labelModelName != null)
        {
            string name = (modelLabels != null && modelIndex < modelLabels.Length)
                ? modelLabels[modelIndex] : prefab.name;
            labelModelName.text = string.Format("{0}   ({1}/{2})", name, modelIndex + 1, n);
        }
        // 底部性状表：当前项高亮
        if (traitButtons != null)
        {
            for (int i = 0; i < traitButtons.Length; i++)
            {
                var btn = traitButtons[i];
                if (btn == null) continue;
                var img = btn.targetGraphic as Image;
                if (img != null) img.color = (i == modelIndex) ? BtnActive : BtnNormal;
            }
        }
        if (orbit != null) orbit.target = host;
    }

    public void PlayState(int index)
    {
        if (index < 0 || index >= stateNames.Length) return;
        current = index;
        paused = false;
        if (animator != null)
        {
            animator.speed = 1f;
            animator.CrossFadeInFixedTime(stateNames[index], 0.15f, 0, 0f);
        }
        RefreshButtonStyles();
    }

    public void TogglePause()
    {
        paused = !paused;
        if (animator != null) animator.speed = paused ? 0f : 1f;
    }

    public void ToggleAutoRotate()
    {
        if (orbit != null) orbit.ToggleAutoRotate();
        RefreshAutoRotateLabel();
    }

    void RefreshButtonStyles()
    {
        Style(btnIdle, labelIdle, current == 0);
        Style(btnWalk, labelWalk, current == 1);
        Style(btnWingbeat, labelWingbeat, current == 2);
    }

    static void Style(Button b, TMP_Text label, bool active)
    {
        if (b != null)
        {
            var img = b.targetGraphic as Image;
            if (img != null) img.color = active ? BtnActive : BtnNormal;
        }
        if (label != null) label.color = active ? TextActive : TextNormal;
    }

    void RefreshAutoRotateLabel()
    {
        if (labelAutoRotate != null)
        {
            bool on = orbit != null && orbit.autoRotate;
            labelAutoRotate.text = on ? "自动旋转：开" : "自动旋转：关";
        }
    }
}
