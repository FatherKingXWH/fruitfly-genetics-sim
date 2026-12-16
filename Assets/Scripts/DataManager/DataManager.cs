using Newtonsoft.Json;
using SK.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

/// <summary>
/// 容器类 用于存放对话的数据
/// </summary>
public class DialogData
{
    public string ID;
    public string Speakname;
    public string Speakimage;
    public string Content;
    public string Audio;
}

/// <summary>
/// 对话数据容器类
/// </summary>
public class Dialog
{
    /// <summary>
    /// 对话1
    /// </summary>
    public List<DialogData> Dialog_Tax;
    /// <summary>
    /// 对话2
    /// </summary>
    public List<DialogData> Dialog_Work;
    /// <summary>
    /// 对话3
    /// </summary>
    public List<DialogData> Dialog_Work1;
}

public class DragItem
{
    public string Sprite;
    public string ItemName;
}

public class Moudle1DragItem
{
    public List<DragItem> DragItem1;
    public List<DragItem> DragItem2;
    public List<DragItem> DragItem3;
    public List<DragItem> DragItem4;
    public List<DragItem> DragItem5;
}

public class DataManager : MonoBehaviour
{
    public Dialog Dialog;
    public Moudle1DragItem Moudle1DragItem;
    public SpriteAtlas useAtlas;
    public SpriteAtlas specialAtlas;
    public WaitForEndOfFrame waitFrame = new WaitForEndOfFrame();
    public WaitForSeconds waitSecond = new WaitForSeconds(1);
    public WaitForFixedUpdate waitFixedUpdate = new WaitForFixedUpdate();
    public System.Random random = new System.Random();

    void Awake()
    {
        LoadData("DialogData", ref Dialog);
        Debug.Log(string.Format("Dialog_Tax:{0}条对话", Dialog.Dialog_Tax.Count));
        Debug.Log(string.Format("Dialog_Work:{0}条对话", Dialog.Dialog_Work.Count));

        LoadData("Moudle1DragItemData", ref Moudle1DragItem);
    }

    public DragItem GetDragItem(string name)
    {
        for (int num = 1; num <= 5; num++)
        {
            List<DragItem> dragItems = (List<DragItem>)Main.DataManager.Moudle1DragItem.GetFieldValue($"DragItem{num}");
            DragItem item = dragItems.Find(delegate (DragItem temp)
            {
                return temp.Sprite == name;
            });
            return item;
        }
        return null;
    }

    public void LoadData<T>(string dataName, ref T data)
    {
        string content = Resources.Load<TextAsset>("Json/" + dataName).text;
        data = JsonConvert.DeserializeObject<T>(content);
    }
}
