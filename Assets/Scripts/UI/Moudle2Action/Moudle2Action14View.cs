using SK.Framework;
using UnityEngine.UI;

public class Moudle2Action14View : Moudle2Action1View
{
    public Text companyNameText;
    private void Start()
    {
        Moudle2 moudle = (Moudle2)Main.MoudleControl.moudle;
        // 261105
        companyNameText.text = moudle.data.startupProjectName + "（个体工商户）";
    }
}
