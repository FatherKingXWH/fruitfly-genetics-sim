using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 393: 用真实解剖果蝇的分级减面模型替换 387 的程序拼装简模（保留关键特征，非 lowpoly）
public static class Bsl2Client393
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_client393.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fly_20261229";
    const string SRC = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/fruitfly_models/out/FruitFly_anesthesia_decimated.fbx";
    const string DST = "Assets/Scene/Test/Models/FlyBody/FruitFly_anesthesia_decimated.fbx";
    const string GEN = "Assets/Scene/Test/Generated";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8); }

    static Bounds UnionBounds(Transform t)
    {
        Bounds b = new Bounds(); bool init = false;
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            if (r.gameObject.activeInHierarchy)
            {
                if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
            }
        return b;
    }

    static void StripExtra(GameObject go)
    {
        var urp = new List<Component>();
        foreach (var c in go.GetComponentsInChildren<Component>(true))
            if (c != null && (c is UniversalAdditionalCameraData || c is UniversalAdditionalLightData)) urp.Add(c);
        foreach (var c in urp) UnityEngine.Object.DestroyImmediate(c);
        var bad = new List<Component>();
        foreach (var c in go.GetComponentsInChildren<Component>(true))
            if (c != null && (c is Camera || c is Light || c is AudioListener || c is Collider)) bad.Add(c);
        foreach (var c in bad) UnityEngine.Object.DestroyImmediate(c);
    }

    static Material LitMat(string name, Color col, float smooth)
    {
        string path = GEN + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.name = name;
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        m.SetColor("_EmissionColor", Color.black);
        m.DisableKeyword("_EMISSION");
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MapFlyMat(string rawName, Material wing)
    {
        string n = (rawName ?? "").ToLowerInvariant();
        if (n.Contains("membrane") || n.Contains("wing")) return wing;
        if (n.Contains("eye") || n.Contains("red") || n.Contains("ocelli")) return LitMat("M_FlyDec_EyeRed", new Color(0.62f, 0.06f, 0.05f, 1f), 0.38f);
        if (n.Contains("black") || n.Contains("bristle")) return LitMat("M_FlyDec_Black", new Color(0.06f, 0.05f, 0.045f, 1f), 0.30f);
        if (n.Contains("brown") || n.Contains("claw")) return LitMat("M_FlyDec_Brown", new Color(0.34f, 0.21f, 0.12f, 1f), 0.40f);
        if (n.Contains("lower") || n.Contains("base")) return LitMat("M_FlyDec_Lower", new Color(0.44f, 0.30f, 0.17f, 1f), 0.55f);
        return LitMat("M_FlyDec_BodyTan", new Color(0.54f, 0.36f, 0.19f, 1f), 0.48f);
    }

    static void Shot(string name, Vector3 pos, Vector3 look, float fov, int w, int h)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam393");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
            cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 100f;
            cam.allowHDR = true; cam.allowMSAA = true;
            cam.transform.position = pos;
            cam.transform.LookAt(look);
            var src = Camera.main;
            var sd = src != null ? src.GetComponent<UniversalAdditionalCameraData>() : null;
            var dd = go.AddComponent<UniversalAdditionalCameraData>();
            if (sd != null) { dd.renderShadows = sd.renderShadows; dd.antialiasing = sd.antialiasing; dd.antialiasingQuality = sd.antialiasingQuality; }
            dd.renderPostProcessing = true;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt; cam.Render();
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
        L("  SHOT " + name);
    }

    [MenuItem("Tools/Art/BSL2/393 Replace Flies With Decimated True Anatomy")]
    static void Run()
    {
        sb.Length = 0;
        L("== 393 decimated anatomy flies " + DateTime.Now.ToString("s"));
        try
        {
            var grp = GameObject.Find("Group_观察台").transform;
            var oldRoot = grp.Find("Obs_SimpleFlies");
            var oldFlies = new List<Transform>();
            if (oldRoot != null) foreach (Transform c in oldRoot) oldFlies.Add(c);
            L("  old primitive flies=" + oldFlies.Count);
            if (oldFlies.Count == 0) { L("NO OLD FLIES"); return; }

            var oldPos = new List<Vector3>();
            var oldRot = new List<Quaternion>();
            var oldSize = new List<Vector3>();
            foreach (var t in oldFlies)
            {
                var b = UnionBounds(t);
                oldPos.Add(b.center); oldRot.Add(t.rotation); oldSize.Add(b.size);
                L("  OLD " + t.name + " c=" + b.center.ToString("F4") + " s=" + b.size.ToString("F4") + " e=" + t.eulerAngles.ToString("F1"));
            }

            Directory.CreateDirectory(Path.GetDirectoryName(DST));
            File.Copy(SRC, DST, true);
            AssetDatabase.ImportAsset(DST, ImportAssetOptions.ForceUpdate);
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(DST);
            L("  imported asset=" + (root == null ? "null" : root.name));
            if (root == null) { L("IMPORT FAILED"); return; }
            StripExtra(root);
            var wing = AssetDatabase.LoadAssetAtPath<Material>(GEN + "/M_Obs_FlyWing.mat");
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++)
                {
                    var nm = r.sharedMaterials[i] != null ? r.sharedMaterials[i].name : "";
                    ms[i] = MapFlyMat(nm, wing);
                    L("    mat " + nm + " -> " + (ms[i] == null ? "null" : ms[i].name));
                }
                r.sharedMaterials = ms;
                r.lightmapIndex = -1;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            // 先测导入后的真实果蝇包围盒，判断长轴并旋到 X 轴
            var probe = UnityEngine.Object.Instantiate(root);
            StripExtra(probe);
            var pb = UnionBounds(probe.transform);
            Vector3 alignedEuler = Vector3.zero;
            if (pb.size.y >= pb.size.x && pb.size.y >= pb.size.z) alignedEuler = new Vector3(0f, 0f, -90f);
            else if (pb.size.z >= pb.size.x && pb.size.z >= pb.size.y) alignedEuler = new Vector3(0f, 90f, 0f);
            probe.transform.rotation = Quaternion.Euler(alignedEuler);
            var ab = UnionBounds(probe.transform);
            L("  anatomy raw size=" + pb.size.ToString("F4") + " aligned size=" + ab.size.ToString("F4") + " alignEuler=" + alignedEuler.ToString("F1"));
            UnityEngine.Object.DestroyImmediate(probe);

            // 删除旧简模并生成 4 只真实解剖减面果蝇
            UnityEngine.Object.DestroyImmediate(oldRoot.gameObject);
            var newRoot = new GameObject("Obs_DecimatedFlies");
            newRoot.transform.SetParent(grp, false);
            for (int k = 0; k < oldFlies.Count; k++)
            {
                var inst = UnityEngine.Object.Instantiate(root);
                inst.name = "Obs_DecimatedFly_" + (k + 1);
                inst.transform.SetParent(newRoot.transform, false);
                StripExtra(inst);
                inst.transform.localScale = Vector3.one;
                inst.transform.rotation = Quaternion.Euler(alignedEuler);
                var b = UnionBounds(inst.transform);
                // 按最大轴等比缩放，保留真实解剖比例（不按三轴拉伸变形）
                float maxOld = Mathf.Max(oldSize[k].x, Mathf.Max(oldSize[k].y, oldSize[k].z));
                float maxNew = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                float s = maxNew > 1e-6f ? maxOld / maxNew : 1f;
                inst.transform.localScale = Vector3.one * s;
                // 对齐中心后再套用原简模姿态
                var b2 = UnionBounds(inst.transform);
                inst.transform.position += oldPos[k] - b2.center;
                // 围绕自身中心旋转到原简模朝向
                var center = UnionBounds(inst.transform).center;
                inst.transform.RotateAround(center, Vector3.up, oldRot[k].eulerAngles.y - alignedEuler.y);
                var bf = UnionBounds(inst.transform);
                L("  NEW " + inst.name + " scale=" + s.ToString("F5") + " c=" + bf.center.ToString("F4") + " s=" + bf.size.ToString("F4"));
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("fly_decimated_close", new Vector3(-5.15f, 1.20f, -1.25f), new Vector3(-5.95f, 0.98f, -0.65f), 36f, 1600, 1000);
            Shot("fly_decimated_station", new Vector3(-4.85f, 1.42f, -1.35f), new Vector3(-5.95f, 0.96f, -0.55f), 42f, 1600, 1000);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[393] done -> " + LOG);
    }
}
