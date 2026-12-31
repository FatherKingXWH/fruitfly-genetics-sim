using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class Bsl2Apply420
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply420.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static readonly Dictionary<string, string> MAP = new Dictionary<string, string> {
        {"housing_white__R_Fit","housing_white__R_Fit_Baked"},
        {"housing_dark__R_Fit","housing_dark__R_Fit_Baked"},
        {"screen","screen_Baked"},
        {"print_grey","print_grey_Baked"},
        {"ui_white","ui_white_Baked"},
        {"ui_cyan","ui_cyan_Baked"},
        {"ui_green","ui_green_Baked"},
        {"steel_brushed__R_Fit","steel_brushed__R_Fit_Baked"},
        {"lamp_green_on","lamp_green_on_Baked"},
        {"door_leaf__R_Fit","door_leaf__R_Fit_Baked"},
        {"cab_white__R_Fit","cab_white__R_Fit_Baked"},
        {"sign_white__R_Fit","sign_white__R_Fit_Baked"},
        {"exit_green","sign_green__E_Rooms_Baked"},
        {"sign_yellow","sign_yellow_Baked"},
        {"sign_black","sign_black_Baked"},
        {"sign_blue","sign_blue_Baked"}
    };

    static void Shot(string name, Vector3 cam, Vector3 look)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam420");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = 55f; c.nearClipPlane = 0.02f; c.farClipPlane = 60f;
        c.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        go.transform.position = cam; go.transform.LookAt(look);
        var rt = new RenderTexture(1200, 800, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        c.targetTexture = rt; c.Render();
        var tex = new Texture2D(1200, 800, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); tex.Apply();
        RenderTexture.active = null; c.targetTexture = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
        L("SHOT " + name);
    }

    [MenuItem("Tools/Art/BSL2/420 Corridor Fittings Baked Material Restore")]
    static void Run()
    {
        sb.Length = 0;
        L("== 420 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Corridor/Corridor_Fittings");
            if (go == null) { L("ERR MISSING Corridor_Fittings"); }
            else
            {
                var r = go.GetComponent<MeshRenderer>();
                var orig = r.sharedMaterials;
                Shot("door_420_before", new Vector3(-3.2f, 1.55f, 5.2f), new Vector3(-6.836f, 1.25f, 5.2f));

                var pool = new Dictionary<string, Material>();
                foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                    if (m != null && !pool.ContainsKey(m.name)) pool[m.name] = m;

                var mats = (Material[])orig.Clone();
                for (int i = 0; i < mats.Length; i++)
                {
                    string cn = mats[i] != null ? mats[i].name : "null";
                    if (!MAP.TryGetValue(cn, out var target) || !pool.TryGetValue(target, out var rep))
                    { L("  SKIP slot" + i + " " + cn); continue; }
                    mats[i] = rep;
                    L("  slot" + i + " " + cn + " -> " + rep.name);
                }
                r.sharedMaterials = mats;
                EditorUtility.SetDirty(r);
                Shot("door_420_after", new Vector3(-3.2f, 1.55f, 5.2f), new Vector3(-6.836f, 1.25f, 5.2f));
                Shot("door_420_after_posX", new Vector3(3.2f, 1.55f, 5.2f), new Vector3(6.836f, 1.25f, 5.2f));
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                L("SAVED");
            }
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[420] done -> " + LOG);
    }
}
