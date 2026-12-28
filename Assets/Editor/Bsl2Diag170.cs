using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 闪烁 / 条纹 诊断（按检索到的 URP 排查顺序）
// 170  Dump Probes Lights Camera URP  —— 反射探针清单、灯清单、URP Asset 限制、相机裁剪面
// 171  Screen Coplanar Check          —— 屏幕材质使用者 + 共面/极近网格（z-fighting 判定）
// 172  Flicker Capture Static 8f      —— 同参数连渲 8 帧（测时间不稳定：TAA/异步编译/realtime 探针）
// 173  Flicker Capture MicroMove 8f   —— 相机每帧右移 0.5mm（测随视角跳变：z-fighting/反射跳变）
public static class Bsl2Diag170
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag170.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/diag170_20261228";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    // ================= 170 =================
    [MenuItem("Tools/Art/BSL2/170 Dump Probes Lights Camera URP")]
    static void Dump()
    {
        sb.Length = 0;
        L("== 170 dump " + DateTime.Now.ToString("s"));
        try
        {
            // ---- 反射探针 ----
            var probes = UnityEngine.Object.FindObjectsOfType<ReflectionProbe>(true);
            L("[REFLECTION PROBES] count=" + probes.Length);
            foreach (var p in probes)
            {
                string texInfo = "none";
                Texture t = p.mode == ReflectionProbeMode.Custom ? p.customBakedTexture : p.bakedTexture;
                if (t != null)
                {
                    var t2 = t as Texture2D;
                    if (t2 != null) texInfo = t2.name + " " + t2.width + "x" + t2.height + " fmt=" + t2.format + " mips=" + t2.mipmapCount;
                    else texInfo = t.name + " type=" + t.GetType().Name;
                }
                Vector3 sz = p.size;
                float minHalf = Mathf.Min(sz.x, Mathf.Min(sz.y, sz.z)) * 0.5f;
                L("  " + p.name + " active=" + (p.gameObject.activeInHierarchy)
                    + " mode=" + p.mode
                    + " res=" + p.resolution
                    + " hdr=" + p.hdr
                    + " size=(" + sz.x.ToString("F2") + "," + sz.y.ToString("F2") + "," + sz.z.ToString("F2") + ")"
                    + " pos=" + p.transform.position.ToString("F2")
                    + " blendDist=" + p.blendDistance.ToString("F3")
                    + " (minHalfFace=" + minHalf.ToString("F3") + (p.blendDistance > minHalf ? "  <<< blendDist > half face" : "") + ")"
                    + " importance=" + p.importance
                    + " intensity=" + p.intensity.ToString("F2")
                    + " boxProj=" + p.boxProjection
                    + " clearFlags=" + p.clearFlags
                    + " cullingMask=" + p.cullingMask
                    + " tex=[" + texInfo + "]");
            }

            // ---- 灯 ----
            var lights = UnityEngine.Object.FindObjectsOfType<Light>(true);
            int realtime = 0, baked = 0, mixed = 0, shadowed = 0, activeAll = 0;
            L("[LIGHTS] count=" + lights.Length);
            foreach (var l in lights)
            {
                bool act = l.gameObject.activeInHierarchy && l.enabled;
                if (act) activeAll++;
                switch (l.lightmapBakeType)
                {
                    case LightmapBakeType.Realtime: realtime++; break;
                    case LightmapBakeType.Baked: baked++; break;
                    case LightmapBakeType.Mixed: mixed++; break;
                }
                if (act && l.shadows != LightShadows.None) shadowed++;
            }
            L("  activeEnabled=" + activeAll + " realtime=" + realtime + " baked=" + baked + " mixed=" + mixed + " activeShadowCasting=" + shadowed);
            foreach (var l in lights)
            {
                if (!l.gameObject.activeInHierarchy) continue;
                L("  " + l.name + " type=" + l.type + " mode=" + l.lightmapBakeType
                    + " intensity=" + l.intensity.ToString("F3") + " range=" + l.range.ToString("F2")
                    + " spotAngle=" + l.spotAngle.ToString("F1") + " shadows=" + l.shadows
                    + " cullingMask=" + l.cullingMask + " layer=" + LayerMask.LayerToName(l.gameObject.layer));
            }

            // ---- URP Asset ----
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null && QualitySettings.renderPipeline != null) urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            L("[URP ASSET] " + (urp == null ? "NULL" : urp.name));
            if (urp != null)
            {
                var so = new SerializedObject(urp);
                string GetF(string pn) { var p = so.FindProperty(pn); return p == null ? "n/a" : p.propertyType == SerializedPropertyType.Float ? p.floatValue.ToString("F3") : p.propertyType == SerializedPropertyType.Integer ? p.intValue.ToString() : p.propertyType == SerializedPropertyType.Boolean ? p.boolValue.ToString() : p.stringValue; }
                L("  supportsHDR=" + urp.supportsHDR
                    + " reflectionProbeBlending=" + urp.reflectionProbeBlending
                    + " reflectionProbeBoxProjection=" + urp.reflectionProbeBoxProjection
                    + " maxAdditionalLightsCount=" + urp.maxAdditionalLightsCount
                    + " mainLightRenderingMode=" + urp.mainLightRenderingMode
                    + " additionalLightsRenderingMode=" + urp.additionalLightsRenderingMode
                    + " renderScale=" + urp.renderScale
                    + " msaa=" + urp.msaaSampleCount);
                L("  [serialized] m_AdditionalLightsPerObjectLimit=" + GetF("m_AdditionalLightsPerObjectLimit")
                    + " m_AdditionalLightShadowsCastPerFrame=" + GetF("m_AdditionalLightShadowsCastPerFrame")
                    + " m_ReflectionProbeBlending=" + GetF("m_ReflectionProbeBlending")
                    + " m_ReflectionProbeBoxProjection=" + GetF("m_ReflectionProbeBoxProjection")
                    + " m_SupportsHDR=" + GetF("m_SupportsHDR")
                    + " m_MainLightShadowsSupported=" + GetF("m_MainLightShadowsSupported")
                    + " m_AdditionalLightShadowsSupported=" + GetF("m_AdditionalLightShadowsSupported")
                    + " m_ShadowDistance=" + GetF("m_ShadowDistance")
                    + " m_SoftShadowsSupported=" + GetF("m_SoftShadowsSupported"));
            }

            // ---- 相机 ----
            var cams = UnityEngine.Object.FindObjectsOfType<Camera>(true);
            L("[CAMERAS] count=" + cams.Length);
            foreach (var c in cams)
            {
                var d = c.GetComponent<UniversalAdditionalCameraData>();
                L("  " + c.name + " active=" + c.gameObject.activeInHierarchy
                    + " near=" + c.nearClipPlane.ToString("F3") + " far=" + c.farClipPlane.ToString("F1")
                    + " depthBufferBits=" + c.depthTextureMode
                    + " aa=" + (d == null ? "no-data" : d.antialiasing.ToString())
                    + " aaQ=" + (d == null ? "-" : d.antialiasingQuality.ToString())
                    + " post=" + (d == null ? "-" : d.renderPostProcessing.ToString())
                    + " renderType=" + (d == null ? "-" : d.renderType.ToString()));
            }

            // ---- 编辑器 / 质量 ----
            L("[EDITOR] asyncShaderCompilation=" + EditorSettings.asyncShaderCompilation
                + " enterPlayModeOptions=" + EditorSettings.enterPlayModeOptionsEnabled);
            L("[QUALITY] vSyncCount=" + QualitySettings.vSyncCount + " pixelLightCount=" + QualitySettings.pixelLightCount
                + " colorSpace=" + PlayerSettings.colorSpace);

            // ---- 屏幕材质 ----
            L("[SCREEN MAT USERS]");
            var seen = new Dictionary<string, List<string>>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (m.name.IndexOf("screen", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (!seen.TryGetValue(m.name, out var list)) { list = new List<string>(); seen[m.name] = list; }
                    if (list.Count < 30) list.Add(r.name);
                }
            foreach (var kv in seen)
                L("  mat " + kv.Key + " users(" + kv.Value.Count + "): " + string.Join(", ", kv.Value));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[170] done -> " + LOG);
    }

    // ================= 171 共面检测 =================
    [MenuItem("Tools/Art/BSL2/171 Screen Coplanar Check")]
    static void Coplanar()
    {
        sb.Length = 0;
        L("== 171 coplanar " + DateTime.Now.ToString("s"));
        try
        {
            var all = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            var screens = new List<MeshRenderer>();
            foreach (var r in all)
            {
                if (!r.gameObject.activeInHierarchy) continue;
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.name.IndexOf("screen", StringComparison.OrdinalIgnoreCase) >= 0) { screens.Add(r); break; }
            }
            L("[SCREEN RENDERERS] " + screens.Count);

            int hits = 0;
            foreach (var s in screens)
            {
                var mf = s.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var sm = mf.sharedMesh;
                var sv = sm.vertices; var st = sm.triangles;
                var M = s.transform.localToWorldMatrix;
                int ns = st.Length / 3;
                if (ns == 0) continue;
                // 屏幕三角形（世界空间）
                var sTris = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Vector3 cen)>();
                for (int i = 0; i < st.Length; i += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(sv[st[i]]);
                    Vector3 b = M.MultiplyPoint3x4(sv[st[i + 1]]);
                    Vector3 c = M.MultiplyPoint3x4(sv[st[i + 2]]);
                    Vector3 n = Vector3.Cross(b - a, c - a);
                    if (n.sqrMagnitude < 1e-12f) continue;
                    n.Normalize();
                    sTris.Add((a, b, c, n, (a + b + c) / 3f));
                }
                if (sTris.Count == 0) continue;

                Bounds sb2 = s.bounds; sb2.Expand(0.03f);
                L("  SCREEN " + s.name + " tris=" + sTris.Count + " bounds=" + sb2.ToString("F3")
                    + " mat=" + string.Join("|", Array.ConvertAll(s.sharedMaterials, x => x == null ? "null" : x.name)));

                foreach (var o in all)
                {
                    if (o == s || !o.gameObject.activeInHierarchy) continue;
                    if (!o.bounds.Intersects(sb2)) continue;
                    var omf = o.GetComponent<MeshFilter>();
                    if (omf == null || omf.sharedMesh == null) continue;
                    var om = omf.sharedMesh;
                    var ov = om.vertices; var ot = om.triangles;
                    if (ot.Length == 0 || ot.Length > 180000) continue;
                    var OM = o.transform.localToWorldMatrix;
                    float bestDist = 999f; int bestCount = 0; Vector3 bestN = Vector3.zero;
                    for (int i = 0; i < ot.Length; i += 3)
                    {
                        Vector3 a = OM.MultiplyPoint3x4(ov[ot[i]]);
                        Vector3 b = OM.MultiplyPoint3x4(ov[ot[i + 1]]);
                        Vector3 c = OM.MultiplyPoint3x4(ov[ot[i + 2]]);
                        Vector3 n = Vector3.Cross(b - a, c - a);
                        if (n.sqrMagnitude < 1e-12f) continue;
                        n.Normalize();
                        foreach (var t in sTris)
                        {
                            float dp = Mathf.Abs(Vector3.Dot(n, t.n));
                            if (dp < 0.985f) continue;
                            // 平面距离（相对各自中心）
                            float d = Mathf.Abs(Vector3.Dot(t.cen - a, n));
                            if (d > 0.004f) continue;
                            // 面积重叠粗判：对方中心在屏幕三角形包围内
                            Vector3 oc = (a + b + c) / 3f;
                            if (!sb2.Contains(oc)) continue;
                            bestCount++;
                            if (d < bestDist) { bestDist = d; bestN = n; }
                        }
                    }
                    if (bestCount > 0)
                    {
                        hits++;
                        L("    >> COPLANAR " + o.name + " tris=" + bestCount + " dist=" + (bestDist * 1000f).ToString("F2") + "mm"
                            + " normal=" + bestN.ToString("F2")
                            + " mats=" + string.Join("|", Array.ConvertAll(o.sharedMaterials, x => x == null ? "null" : x.name))
                            + " static=" + o.gameObject.isStatic + " layer=" + LayerMask.LayerToName(o.gameObject.layer));
                    }
                }
            }
            L("[RESULT] coplanar pairs = " + hits);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[171] done -> " + LOG);
    }

    // ================= 172 / 173 连续帧捕获 =================
    static int frameIdx = 0;
    static int mode = 0; // 0 static, 1 micromove
    static Camera capCam;
    static GameObject capGo;
    static Vector3 basePos;
    static RenderTexture capRt;
    const int W = 1280, H = 720, N = 8;

    [MenuItem("Tools/Art/BSL2/172 Flicker Capture Static 8f")]
    static void CapStatic() { StartCapture(0); }

    [MenuItem("Tools/Art/BSL2/173 Flicker Capture MicroMove 8f")]
    static void CapMove() { StartCapture(1); }

    static void StartCapture(int m)
    {
        sb.Length = 0;
        mode = m; frameIdx = 0;
        Directory.CreateDirectory(OUT);
        L("== " + (m == 0 ? "172 static" : "173 micromove") + " " + DateTime.Now.ToString("s"));
        try
        {
            // 目标：细胞计数仪屏幕（之前 on_cellcounter 视角）
            MeshRenderer target = null;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                if (r.name == "E14_CellCounter") { target = r; break; }
            if (target == null) { L("ERR E14_CellCounter not found"); Flush(); return; }
            Vector3 c = target.bounds.center;
            basePos = c + new Vector3(0f, 0.28f, 0.75f);

            capGo = new GameObject("__cap170cam");
            capCam = capGo.AddComponent<Camera>();
            capCam.fieldOfView = 45f; capCam.nearClipPlane = 0.02f; capCam.farClipPlane = 80f;
            capCam.transform.position = basePos;
            capCam.transform.rotation = Quaternion.LookRotation((c - basePos).normalized, Vector3.up);
            var src = Camera.main;
            if (src != null)
            {
                var sd = src.GetComponent<UniversalAdditionalCameraData>();
                var dd = capGo.AddComponent<UniversalAdditionalCameraData>();
                if (sd != null)
                {
                    dd.renderPostProcessing = sd.renderPostProcessing;
                    dd.renderShadows = sd.renderShadows;
                    dd.antialiasing = sd.antialiasing;
                    dd.antialiasingQuality = sd.antialiasingQuality;
                }
            }
            capRt = new RenderTexture(W, H, 24);
            capCam.targetTexture = capRt;
            EditorApplication.update += OnCapUpdate;
            L("capture started, target=E14_CellCounter camPos=" + basePos.ToString("F3"));
        }
        catch (Exception e) { L("ERR " + e); CleanupCap(); Flush(); }
    }

    static void OnCapUpdate()
    {
        try
        {
            if (capCam == null) { EditorApplication.update -= OnCapUpdate; return; }
            // 微动：每帧沿相机右方向 0.5mm
            if (mode == 1)
                capCam.transform.position = basePos + capCam.transform.right * (0.0005f * frameIdx);
            capCam.Render();
            RenderTexture.active = capRt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(OUT, (mode == 0 ? "st_" : "mv_") + frameIdx.ToString("D2") + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex);
            L("  frame " + frameIdx);
            frameIdx++;
            if (frameIdx >= N)
            {
                EditorApplication.update -= OnCapUpdate;
                L("capture done");
                CleanupCap();
                Flush();
                Debug.Log("[170] capture done -> " + OUT);
            }
        }
        catch (Exception e)
        {
            L("ERR " + e);
            EditorApplication.update -= OnCapUpdate;
            CleanupCap(); Flush();
        }
    }

    static void CleanupCap()
    {
        try { if (capGo != null) UnityEngine.Object.DestroyImmediate(capGo); } catch { }
        try { if (capRt != null) { capRt.Release(); UnityEngine.Object.DestroyImmediate(capRt); } } catch { }
        capGo = null; capCam = null; capRt = null;
    }
}
