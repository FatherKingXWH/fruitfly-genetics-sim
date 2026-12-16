using SK.Framework;
using SK.Framework.UI;
using System.Collections.Generic;
using UnityEngine;

public class Moudle2View2 : Moudle2View1
{
    // 四段法律形态介绍语音：Moudle2View2_0~3.mp3（Audio_260619 下）
    private int lastAudioIdx = -1;

    protected override void OnInit(IViewData data)
    {
        base.OnInit(data);
        contentList = new List<string>
        {
            "<b><size=26>个体工商户</size></b>\n\u3000\u3000指在法律允许的范围内，依法经核准登记，从事工商经营活动的自然人或者家庭。单个自然人申请个体经营，应当是16周岁以上有劳动能力的自然人。家庭申请个体经营，作为户主的个人应该有经营能力，其他家庭成员不一定都有经营能力。个体工商户享有合法财产权，包括对自己所有的合法财产享有占有、使用、收益和处分的权利，以及依据法律和合同享有各种债权。",
            "<b><size=26>个人独资企业</size></b>\n\u3000\u3000指个人出资经营、归个人所有和控制、由个人承担经营风险和享有全部经营收益的企业。个人独资企业的企业负责人就是投资者本人。按照我国现行税法有关规定，私营独资企业取得的生产经营所得和其他所得，应按规定缴纳私营个人所得税。",
            "<b><size=26>合伙企业</size></b>\n\u3000\u3000指由各合伙人订立合伙协议，共同出资，共同经营，共享收益，共担风险，并对企业债务承担无限连带责任的营利性组织。也是指自然人、法人和其他组织依照《中华人民共和国合伙企业法》在中国境内设立的，由两个或两个以上的自然人通过订立合伙协议，共同出资经营、共负盈亏、共担风险的企业组织形式。合伙企业一般无法人资格，不缴纳企业所得税，缴纳个人所得税。类型有普通合伙企业和有限合伙企业。其中普通合伙企业又包含特殊的普通合伙企业。",
            "<b><size=26>有限责任公司</size></b>\n\u3000\u3000简称有限公司，中国的有限责任公司是指根据《中华人民共和国公司登记管理条例》规定登记注册，由五十个以下的股东出资设立，每个股东以其所认缴的出资额为限对公司承担有限责任，公司以其全部资产对公司债务承担全部责任的经济组织。 有限责任公司包括国有独资公司以及其他有限责任公司。",
        };
        button.onClick.AddListener(StartLab);
        for (int i = 0; i < toggleParent.childCount; i++)
        {
            toggleParent.GetChild(i).gameObject.SetClick(LoadContentView2);
        }
        contentText.text = contentList[0];
    }

    // 进入界面：默认读提示语「点击各选项可查看对应的法律形态介绍，本实验默认以个体工商户法律形态为例进行」
    protected override void OnShow(IViewData data)
    {
        base.OnShow(data);
        lastAudioIdx = -1;
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2View2_Tip");
    }

    // 切换到某个法律形态：播放对应介绍语音
    protected override void LoadContentView2(GameObject obj)
    {
        base.LoadContentView2(obj);
        int idx;
        if (int.TryParse(obj.name, out idx))
        {
            PlayAudioByIdx(idx);
        }
    }

    private void PlayAudioByIdx(int idx)
    {
        if (idx < 0 || idx > 3) return;
        if (lastAudioIdx == idx) return;    // 重复点同一项不重播，避免打断
        lastAudioIdx = idx;
        Main.AudioControl.PlayAudio("Audio_260619/Moudle2View2_" + idx);
    }

    protected override void StartLab()
    {
        nextAction?.Invoke();
    }
}
