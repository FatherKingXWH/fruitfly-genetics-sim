using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Diag419
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag419.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    [MenuItem("Tools/Art/BSL2/419 Fittings Raw Material Audit")]
    static void Run()
    {
        sb.Length = 0;
        L("== 419 " + DateTime.Now.ToString("s"));
        try
        {
            var pool = new Dictionary<string, Material>();
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                if (m != null && !pool.ContainsKey(m.name)) pool[m.name] = m;
            L("BAKED POOL=" + pool.Count);

            var raw = new HashSet<string>();
            var map = new Dictionary<string, string> {
                {"housing_white__R_Fit","housing_white__R_Fit_Baked"},
                {"housing_grey__R_Fit","housing_grey__R_Fit_Baked"},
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
            foreach (var kv in map)
                if (!pool.ContainsKey(kv.Value)) L("MISSING BAKED " + kv.Key + " -> " + kv.Value);

            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!r.gameObject.name.Contains("Fittings")) continue;
                    string p = AssetDatabase.GetAssetPath(r.gameObject);
                    var mats = r.sharedMaterials;
                    var audit = new List<string>();
                    int rawSlots = 0;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var mm = mats[i];
                        string cn = mm == null ? "null" : mm.name;
                        string ap = mm == null ? "" : AssetDatabase.GetAssetPath(mm);
                        bool isRawFbx = ap.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);
                        if (isRawFbx)
                        {
                            rawSlots++;
                            raw.Add(cn);
                            audit.Add(cn + (map.ContainsKey(cn) ? "=>" + map[cn] : "=>NO_MAP"));
                        }
                        else audit.Add(cn + "(ok)");
                    }
                    if (rawSlots > 0)
                        L(r.gameObject.name + " rawSlots=" + rawSlots + "/" + mats.Length + " | " + string.Join(", ", audit));
                }
            L("RAW NAMES=" + string.Join(",", raw));
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[419] done -> " + LOG);
    }
}
