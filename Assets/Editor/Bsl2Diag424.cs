using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Diag424
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag424.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name)
    {
        var go = new GameObject("Diag424Cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 48f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100f;
        cam.transform.position = new Vector3(-1.6f, 1.55f, -3.2f);
        cam.transform.LookAt(new Vector3(-1.6f, 1.35f, 0.0f));
        var ucd = go.AddComponent<UniversalAdditionalCameraData>();
        ucd.renderPostProcessing = false;
        var rt = new RenderTexture(1200, 800, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1200, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(SHOTS, name + ".png"), tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
    }

    static string HierPath(Transform t)
    {
        string s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    [MenuItem("Tools/Art/BSL2/424 Which Renderer Draws Shelf")]
    static void Run()
    {
        sb.Length = 0;
        L("== 424 " + DateTime.Now.ToString("s"));
        try
        {
            var shelf = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_IslandShelf");
            var r = shelf.GetComponent<MeshRenderer>();
            L("shelf renderer enabled=" + r.enabled + " go active=" + shelf.activeSelf
              + " mats=" + string.Join(",", Array.ConvertAll(r.sharedMaterials, x => x == null ? "null" : x.name + "#" + x.GetInstanceID())));

            L("== ALL RENDERERS NEAR SHELF VOLUME (x -3.5..1.5, y 0.8..2.0, z -0.5..0.5)");
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var rr in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var b = new Bounds(rr.transform.position, Vector3.zero);
                    var mf = rr.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null) b = mf.sharedMesh.bounds;
                    var wp = rr.transform.TransformPoint(b.center);
                    var sz = Vector3.Scale(b.size, rr.transform.lossyScale);
                    if (wp.x > -4.5f && wp.x < 2.5f && wp.y > 0.5f && wp.y < 2.3f && Mathf.Abs(wp.z) < 1.2f)
                    {
                        L("  " + HierPath(rr.transform) + " active=" + rr.gameObject.activeSelf + " enabled=" + rr.enabled
                          + " pos=" + rr.transform.position.ToString("F2") + " center=" + wp.ToString("F2") + " size=" + sz.ToString("F2")
                          + " mesh=" + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.name + "#" + mf.sharedMesh.GetInstanceID() : "null")
                          + " mats=" + string.Join(",", Array.ConvertAll(rr.sharedMaterials, x => x == null ? "null" : x.name + "#" + x.GetInstanceID())));
                    }
                }

            Selection.activeObject = null;
            r.enabled = false;
            Shot("shelf_424_hidden");
            r.enabled = true;
            // 再试把 r.materials 设置纯红（非 sharedMaterials）
            var orig = r.sharedMaterials;
            var red = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            red.SetColor("_BaseColor", new Color(1, 0, 0));
            var reds = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < reds.Length; i++) reds[i] = red;
            r.materials = reds;
            Shot("shelf_424_red_materials");
            r.sharedMaterials = orig;
            UnityEngine.Object.DestroyImmediate(red);
            L("RESTORED");
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Diag424] done");
    }
}
