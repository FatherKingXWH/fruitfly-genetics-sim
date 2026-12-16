/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：UIPanel_UserLogin.cs
* 文件版本：1.0
* 创建时间：2023/07/28 11:24:46
* 作者名称：TZY
* 文件描述：

*****************************************************/

using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine.Networking;
using UnityEngine.UI;
using WisdomTree.Common.Function;

namespace WisdomTree.Common.Function
{
    /// <summary>
    /// 登录面板
    /// </summary>
    public class UIPanel_UserLogin : MonoBehaviour
    {
        [SerializeField] private InputField m_InputField_PhoneNumber;
        [SerializeField] private InputField m_InputField_Password;
        [SerializeField] private InputField m_InputField_Captcha;
        [SerializeField] private RawImage m_RawImage_Captcha;
        [SerializeField] private Button m_Button_Login;
        [SerializeField] private Text m_Text_Msg;
        [SerializeField] private Button m_Button_ShowPassword;
        [SerializeField] private Button m_Button_HidePassword;
        private readonly string _loginUrl =
            "https://user.zhihuishu.com/zhsuser/mini/virtualLogin?captcha={0}&mobile={1}&passWord={2}";

        private readonly string _captchaUrl = "https://user.zhihuishu.com/zhsuser/image/imageCaptcha";

        private void Awake()
        {
            m_Button_ShowPassword.onClick.AddListener(OnClickShowPassword);
            m_Button_HidePassword.onClick.AddListener(OnClickHidePassword);
        }

        private void OnDestroy()
        {
            m_Button_ShowPassword.onClick.RemoveListener(OnClickShowPassword);
            m_Button_HidePassword.onClick.RemoveListener(OnClickHidePassword);
        }

        private void Start()
        {
            OnClickRefreshCaptcha();
        }

        private void OnClickShowPassword()
        {
            m_InputField_Password.contentType = InputField.ContentType.Alphanumeric;
            m_Button_ShowPassword.gameObject.SetActive(false);
            m_Button_HidePassword.gameObject.SetActive(true);
            m_InputField_Password.ForceLabelUpdate();
        }

        private void OnClickHidePassword()
        {
            m_InputField_Password.contentType = InputField.ContentType.Password;
            m_Button_ShowPassword.gameObject.SetActive(true);
            m_Button_HidePassword.gameObject.SetActive(false);
            m_InputField_Password.ForceLabelUpdate();
        }

        public void OnClickLogin()
        {
            string phoneNumber = m_InputField_PhoneNumber.text;
            string password = m_InputField_Password.text;
            string captcha = m_InputField_Captcha.text;

            if (string.IsNullOrEmpty(phoneNumber))
            {
                m_Text_Msg.text = "手机号不能为空";
                return;
            }

            if (phoneNumber.Length != 11)
            {
                m_Text_Msg.text = "手机号格式不正确";
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                m_Text_Msg.text = "密码不能为空";
                return;
            }

            if (string.IsNullOrEmpty(captcha))
            {
                m_Text_Msg.text = "验证码不能为空";
                return;
            }

            if (captcha.Length != 4)
            {
                m_Text_Msg.text = "验证码格式不正确";
                return;
            }

            m_Button_Login.interactable = false;

            string str = string.Format(_loginUrl, captcha, phoneNumber, password);

            Debug.Log(str);

            Communication.Instance.StartCoroutine(Login());

            //TODO
            IEnumerator Login()
            {
                UnityWebRequest www = UnityWebRequest.Get(str);
                yield return www.SendWebRequest();

                if (www.isNetworkError || www.isHttpError)
                {
                    Debug.LogError("Error loading login: " + www.error);
                    m_Button_Login.interactable = true;
                    m_Text_Msg.text = "登录失败";
                }
                else
                {
                    Debug.Log(www.downloadHandler.text);
                    RootObject rootObject = JsonConvert.DeserializeObject<RootObject>(www.downloadHandler.text);
                    if (rootObject.status == 200)
                    {
                        Debug.Log("登录成功");
                        //0 128 0 255
                        m_Text_Msg.color = new Color(0, 128 / 255f, 0, 1);
                        m_Text_Msg.text = $"登录成功，欢迎{rootObject.rt.realName}，3s后关闭界面";
                        //TODO
                        //保存用户信息
                        Communication.Instance.OnLocalLogin(rootObject);
                        //3s后关闭面板
                        yield return new WaitForSeconds(3);
                        Destroy(gameObject);
                    }
                    else
                    {
                        Debug.Log(rootObject.msg);
                        m_Button_Login.interactable = true;
                        m_Text_Msg.text = rootObject.msg;
                    }
                }
            }
        }

        /// <summary>
        /// 刷新验证码
        /// </summary>
        public void OnClickRefreshCaptcha()
        {
            Communication.Instance.StartCoroutine(LoadCaptchaTexture());

            //TODO
            IEnumerator LoadCaptchaTexture()
            {
                UnityWebRequest www = UnityWebRequestTexture.GetTexture(_captchaUrl);
                yield return www.SendWebRequest();

                if (www.isNetworkError || www.isHttpError)
                {
                    Debug.LogError("Error loading captcha: " + www.error);
                }
                else
                {
                    Texture2D captchaTexture = DownloadHandlerTexture.GetContent(www);
                    if (captchaTexture != null)
                    {
                        m_RawImage_Captcha.texture = captchaTexture;
                        if (!m_RawImage_Captcha.gameObject.activeSelf)
                            m_RawImage_Captcha.gameObject.SetActive(true);
                    }
                }
            }
        }

        public void OnClickSkipLogin()
        {
            Destroy(gameObject);
        }
    }

    public class Rt
    {
        /// <summary>
        /// 姓名
        /// </summary>
        public string realName { get; set; }

        /// <summary>
        /// 头像
        /// </summary>
        public string avatar { get; set; }

        /// <summary>
        /// uuid
        /// </summary>
        public string uuid { get; set; }
    }

    public class RootObject
    {
        public int status { get; set; }
        public long currentTime { get; set; }
        public string msg { get; set; }
        public Rt rt { get; set; }
    }
}