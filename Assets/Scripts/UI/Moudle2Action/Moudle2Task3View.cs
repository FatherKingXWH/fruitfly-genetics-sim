using SK.Framework;
using SK.Framework.UI;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2Task3View : Moudle2Action1View
{
    public Text companyNameText;

    private void Start()
    {
        Moudle2 moudle = (Moudle2)Main.MoudleControl.moudle;

        Debug.Log("moudle.data.companyNameLi.Count: " + moudle.data.companyNameLi.Count);
        // 取用随机名称
        //int randomIdx = Random.Range(0, moudle.data.companyNameLi.Count - 1);
        //Debug.Log("randomIdx: " + randomIdx);
        //companyNameText.text = moudle.data.companyNameLi[randomIdx];
        
        // 260620 固定企业名称
        //companyNameText.text = "蓬莱市镜花水月工艺品店";

        // 261105
        companyNameText.text = moudle.data.startupProjectName + "（个体工商户）";
    }

    public void ShowButton(bool show)
    {
        nextButton.gameObject.SetActive(show);
    }
}