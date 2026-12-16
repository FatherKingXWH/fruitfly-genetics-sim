## 实验报告 ##
<br/>

1. 只上传分数
```csharp
/// <param name="score">分数</param>
/// <param name="responseAction">响应事件</param>
public static void UploadReport(double score, Action<string> responseAction = null)
```
```csharp
//只上传分数
Communication.UploadReport(10);

//上传分数并打开链接
Communication.UploadReport(10, "实验总结内容", url => Communication.OpenWebReport(url));
```

2. 上传完整实验报告
```csharp
/// <param name="score">分数</param>
/// <param name="ReportSummary">实验报告总结</param>
/// <param name="responseAction">响应事件</param>
/// <param name="reportModels">模块</param>
public static void UploadReport(double score, string ReportSummary, Action<string> responseAction, params Model[] reportModels)
```
```csharp
//文本，多图，动图，键值对，附件
Communication.UploadReport(10, "实验总结内容", url => Communication.OpenWebReport(url),
    new Model("实验目的",
        new Content("文字内容", "实验目的内容")
    ),
    new Model("实验内容"
        , new Content("多图内容", new Texture2D[] { whiteTex, redTex }, Content.ImageType.Static)
        , new Content("动图内容", new Texture2D[] { whiteTex, redTex }, Content.ImageType.Dynamic)
        , new Content("键值对", new Dictionary<string, double>() { { "a", 0 }, { "b", 1 } })
        , new Content("附件", ("test.doc", bytes))
    )
);
```
3. 上传完整实验报告并对接实验空间
```csharp
/// <param name="score">分数</param>
/// <param name="ReportSummary">实验报告总结</param>
/// <param name="responseAction">响应事件</param>
/// <param name="steps">步骤（ilab对接内容，需提供十步以上）</param>
/// <param name="reportModels">模块</param>
public static void UploadReport(double score, string ReportSummary, Action<string> responseAction, Step[] steps, params Model[] reportModels)
```
```csharp
//只对接到实验空间
List<Step> steps = new List<Step>();
steps.Add(new Step(0, "步骤0", time0Start, time0End, 20, 5, 10, 1, "", "", ""));
steps.Add(new Step(1, "步骤1", time1Start, time1End, 20, 5, 10, 1, "", "", ""));
... //这里需要十步以上
Communication.UploadReport(10, "", null, steps.ToArray());

//上传完整实验报告并对接实验空间
... 
Communication.UploadReport(10, "实验总结内容", url => Communication.OpenWebReport(url), steps.ToArray(), models);
```
4. 用户设置（仅用于编辑环境）
```csharp
/// <param name="user"></param>
public static void SetTestUser(TestUser user)
```
- 一次实验只上传一次实验报告
- 实验分数范围为[0,100]
- 编辑环境与本地环境实验报告会发送到测试课程，上线后实验报告会发送到相应课程
- 对接实验空间的步骤数组长度需要大于等于10，且每个步骤的结束时间要大于开始时间

---
## 文件上传与下载 ##
<br/>

1.上传图片
```csharp
public static void UploadImage(Texture2D texture, Action<string> responseAction)
```

---
## 课程配置与用户存档  ##
<br/>

1.保存用户存档
```csharp
public static void UploadText(string key, string data, Action<string> responseAction)
```
2.读取用户存档
```csharp
public static void DownloadText(string key, Action<string> responseAction)
```
- 用户存档只支持登录用户使用
- 上述方法使用类似PlayerPrefs

3.读取课程配置
```csharp
public static void DownloadConfig(string key, Action<string> responseAction)
```
- 课程配置内容由产品负责人创建


---
## 大明白空间对接 ##
<br/>

1.大明白空间对接
```csharp
public static void OpenChatGPT(UploadChatGPTDate data, Action<DownloadChatGPTDate> responseAction, Action<string> errorAction)
```