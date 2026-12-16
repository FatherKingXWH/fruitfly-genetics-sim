using SK.Framework.Actions;
using SK.Framework.Audio;
using SK.Framework.Debugger;
using SK.Framework.Events;
using SK.Framework.FSM;
using SK.Framework.Log;
using SK.Framework.Networking;
using SK.Framework.ObjectPool;
using SK.Framework.Resource;
using SK.Framework.Timer;
using SK.Framework.UI;
using UnityEngine;

namespace SK.Framework
{
    [DisallowMultipleComponent]
    [AddComponentMenu("SKFramework/Main")]
    public class Main : MonoBehaviour
    {
        public static ActionsComponent Actions { get; private set; }

        public static AudioComponent Audio { get; private set; }

        public static CustomComponent Custom { get; private set; }

        public static DebuggerComponent Debugger { get; private set; }

        public static EventComponent Events { get; private set; }

        public static TimerComponent Timer { get; private set; }

        public static FSMComponent FSM { get; private set; }

        public static LogComponent Log { get; private set; }

        public static ObjectPoolComponent ObjectPool { get; private set; }

        public static ResourceComponent Resource { get; private set; }

        public static UIComponent UI { get; private set; }

        public static WebRequestComponent WebRequest { get; private set; }

        public static LabReport LabReport { get; private set; }

        public static MoudleControl MoudleControl { get; private set; }

        public static DataManager DataManager { get; private set; }

        public static CameraControl CameraControl { get; private set; }

        public static AudioControl AudioControl { get; private set; }

        public static Animator robotAnimator { get; private set; }

        public int NextScene;

        private void Awake()
        {
            DontDestroyOnLoad(this);
            Audio = GetComponentInChildren<AudioComponent>();
            Custom = GetComponentInChildren<CustomComponent>();
            ObjectPool = GetComponentInChildren<ObjectPoolComponent>();
            Timer = GetComponentInChildren<TimerComponent>();
            FSM = GetComponentInChildren<FSMComponent>();
            Log = GetComponentInChildren<LogComponent>();
            Events = GetComponentInChildren<EventComponent>();
            Actions = GetComponentInChildren<ActionsComponent>();
            Resource = GetComponentInChildren<ResourceComponent>();
            WebRequest = GetComponentInChildren<WebRequestComponent>();
            UI = GetComponentInChildren<UIComponent>();
            LabReport = GetComponentInChildren<LabReport>();
            MoudleControl = GetComponentInChildren<MoudleControl>();
            DataManager = GetComponentInChildren<DataManager>();
            CameraControl = GetComponentInChildren<CameraControl>();
            AudioControl = GetComponentInChildren<AudioControl>();
            robotAnimator = GetComponentInChildren<Animator>();

#if UNITY_EDITOR
            Debugger = GetComponentInChildren<DebuggerComponent>();
#endif
        }

        public static void RobotStartTalk()
        {
            robotAnimator.SetBool("talk", true);
        }

        public static void RobotStopTalk()
        {
            robotAnimator.SetBool("talk", false);
        }

        private void Start()
        {
            Log.Info("Main Start");
            //UI.LoadingView<IndexView>();
        }

        private void Update()
        {
#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.B))
            {
                UI.DoBack();
            }
#endif
        }
        private void OnDestroy()
        {
            Actions = null;
            Audio = null;
            Custom = null;
            Debugger = null;
            Events = null;
            Timer = null;
            FSM = null;
            Log = null;
            ObjectPool = null;
            Resource = null;
            UI = null;
            WebRequest = null;
        }

        [RuntimeInitializeOnLoadMethod]
        public static void Init()
        {
            Resources.Load<GameObject>("SKFramework").Instantiate();
            UI.ShowOrLoadView<MainView>();
            //DataManager.ToadData();
        }
    }
}