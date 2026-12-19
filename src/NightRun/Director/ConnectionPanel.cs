using System;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace NightRunRatDirector
{
    internal sealed partial class DeepSeekRequest
    {
        internal const string ModelName="deepseek-flash";
        internal static byte[] CheckPayload() => Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new {
            model=ModelName, reasoning_effort="none", max_tokens=8, temperature=0,
            messages=new[]{new {role="user",content="Reply only with OK."}}
        }));

        // Empty result indicates a completed, authenticated model response.
        internal static string CheckResult(long http,bool transport,bool timeout,string body)
        {
            if(timeout) return "连接超时，请检查网络后重试。";
            switch(http) {
                case 401: return "密钥无效，请检查后重新输入。";
                case 402: return "DeepSeek 余额不足，请充值后重试。";
                case 403: return "没有模型访问权限，请检查账号。";
                case 429: return "请求过于频繁，请稍后重试。";
                case 0: return "无法连接 DeepSeek，请检查网络。";
            }
            if(http>=500) return "DeepSeek 服务繁忙，请稍后重试。";
            if(http!=200) return $"请求失败（HTTP {http}），请稍后重试。";
            if(!transport) return "连接中断，请检查网络后重试。";
            try {
                var root=JObject.Parse(body??"");
                var first=(root["choices"] as JArray)?.First as JObject;
                var answer=(first?["message"] as JObject)?["content"] as JValue;
                if(root["error"]==null && answer?.Value is string text && !string.IsNullOrWhiteSpace(text))
                    return "";
            } catch(JsonException) {}
            return "回复无效，请稍后重试。";
        }
        internal string CheckConnection()
        {
            if(!IsDone) return CheckResult(0,false,true,null);
            long code=request.Code;
            bool ok=request.Success;
            return CheckResult(code,ok,!ok && code==0 && elapsed.ElapsedMilliseconds>=9500,
                ok && code==200 ? request.Text : null);
        }
    }

    public sealed partial class Director
    {
        // A null poll result means the asynchronous request is still in progress.
        private Func<string> probe;
        private Action releaseProbe;
        private static (Func<string> Poll,Action Dispose) Connect(string key)
        {
            var request=new DeepSeekRequest(key,DeepSeekRequest.CheckPayload(),null);
            return (() => request.IsDone || request.Expired ? request.CheckConnection() : null,
                    request.Dispose);
        }
        private string connectionError="";
        private bool focusKey;
        private void OpenPanel()
        {
            if(show) return;
            show=true;
            keyInput="";
            focusKey=true;
        }
        private void ClosePanel()
        {
            show=openedForKey=focusKey=false;
            keyInput="";
            CancelProbe();
        }
        // IMGUI and the host EventSystem can dispatch the same release in either order.
        // Keep this guard for the closing frame even if the challenge window redraws.
        private int? dismissedAt;
        internal bool CapturesClick => show || (dismissedAt.HasValue && dismissedAt.Value == Time.frameCount);

        private void DismissPanel()
        {
            dismissedAt = Time.frameCount;
            ClosePanel();
        }

        private void CancelProbe()
        {
            var release=releaseProbe;
            releaseProbe=null;
            probe=null;
            if (!connected) Online.Provider?.Reset();
            release?.Invoke();
        }
        private void ConfirmKey(Func<string,(Func<string> Poll,Action Dispose)> connect)
        {
            if(!show || cardJob!=null || probe!=null || connected || !ready) return;
            string candidate=keyInput.Trim().Trim('\uFEFF','\u200B').Trim();
            if(!ValidKeyText(candidate))
            {
                connectionError="请输入完整密钥，不能包含空格或中文。";
                focusKey=true;
                return;
            }
            connectionError="";
            try {
                (probe,releaseProbe)=connect(candidate);
            }
            catch(Exception) {
                CancelProbe();
                connectionError="无法发送请求，请检查游戏网络。";
            }
        }
        private void PollProbe()
        {
            if(probe==null) return;
            bool finished=true;
            try {
                var result=probe();
                if(result==null) { finished=false; return; }
                connectionError=result;
                if(connectionError.Length==0) {
                    Online.Provider?.AcceptProbe();
                    connected=true;
                    keyInput="";
                    RefreshChallenge();
                } else focusKey=true;
            }
            catch(Exception) { connectionError="连接中断，请稍后重试。"; }
            finally { if(finished) CancelProbe(); }
        }

        internal static float PanelScale(int width,int height) =>
            Math.Min(Math.Min((width-20f)/620f,(height-20f)/340f),
                     Math.Max(1f, Math.Min(2f,Math.Min(width/1920f,height/1080f))));
        private static Rect PanelRect()
        {
            float s=PanelScale(Screen.width,Screen.height);
            float w=Mathf.Round(620*s),h=Mathf.Round(340*s);
            return new Rect(Mathf.Round((Screen.width-w)/2f),Mathf.Round((Screen.height-h)/2f),w,h);
        }

        private const string OfflineNotice = "当前为离线模式。\n使用 AI 指挥需启用可选扩展\n「长夜 · 鲸歌联网指挥」。";

        private GUIStyle titleFace,bodyFace,helpFace,actionFace,keyFace,closeFace;
        private int uiSize;
        private void StylePanel(float s)
        {
            int size=Mathf.Max(12,Mathf.RoundToInt(22*s));
            if(titleFace!=null && size==uiSize) return;
            uiSize=size;
            if(font==null) font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},size);
            GUIStyle Face(int pt,bool bold=false,bool center=false)
            {
                var f=new GUIStyle { font=font??GUI.skin.font, fontSize=Mathf.RoundToInt(pt*s),
                    fontStyle=bold ? FontStyle.Bold : FontStyle.Normal, richText=false,
                    clipping=TextClipping.Clip,alignment=center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft };
                f.normal.textColor=Color.white;
                return f;
            }
            titleFace=Face(31,true);
            bodyFace=Face(22);
            helpFace=Face(18);
            actionFace=Face(23,true,true);
            closeFace=Face(20,false,true);
            keyFace=Face(24);
            keyFace.padding=new RectOffset(Mathf.RoundToInt(14*s),Mathf.RoundToInt(14*s),0,0);
            keyFace.wordWrap=false;
            keyFace.stretchWidth=false;
            keyFace.focused.textColor=keyFace.hover.textColor=keyFace.active.textColor=Color.white;
        }
        private static void Paint(Rect area,Color color)
        {
            if(Event.current.type!=UnityEngine.EventType.Repaint) return;
            var old=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color=old;
        }
        private static void Caption(Rect area,string message,GUIStyle face,Color ink)
        {
            face.normal.textColor=ink;
            GUI.Label(area,message,face);
        }
        private static bool Press(Rect area,string text,GUIStyle face,bool primary,bool enabled=true)
        {
            bool hot=enabled && area.Contains(Event.current.mousePosition);
            Paint(area,!enabled ? new Color(.17f,.24f,.3f) : primary ?
                (hot ? new Color(.53f,1f,.93f) : new Color(.31f,.91f,.85f)) :
                (hot ? new Color(.21f,.29f,.36f) : new Color(.13f,.19f,.26f)));
            bool click=enabled && GUI.Button(area,GUIContent.none,GUIStyle.none);
            Caption(area,text,face,!enabled ? new Color(.72f,.79f,.84f) : primary ? new Color(.02f,.12f,.16f) : Color.white);
            return click;
        }
        private void OnGUI()
        {
            if(!initialized)return;
            if(HiveStrip.Context!=null && !show){DrawBattleNotice(HiveStrip.Context);if(HiveStrip.Context.StorageOpen)return;}
            if(!show && cardJob==null)return;
            var old=GUI.color;
            int depth=GUI.depth;
            GUI.color=Color.white;
            GUI.depth=-990;
            try
            {
                float s=PanelScale(Screen.width,Screen.height);
                StylePanel(s);
                Rect panel=PanelRect();
                Rect At(float x,float y,float w,float h) => new Rect(
                    panel.x+Mathf.Round(x*s),panel.y+Mathf.Round(y*s),Mathf.Round(w*s),Mathf.Round(h*s));
                var cyan=new Color(.36f,.95f,.89f);
                var muted=new Color(.77f,.84f,.91f);
                var dark=new Color(.05f,.085f,.14f);
                if(cardJob!=null)
                {
                    panel.y=12;
                    Paint(At(54,0,512,68),dark);
                    Caption(At(76,8,292,52),"鲸歌正在指挥敌方…",bodyFace,Color.white);
                    if(Press(At(370,10,182,48),"跳过本轮",closeFace,false)) Guard(SkipFixtureTurnRequest);
                    return;
                }
                var e=Event.current;
                if(e.type==UnityEngine.EventType.KeyDown && e.keyCode==KeyCode.Escape)
                { e.Use(); DismissPanel(); return; }
                Paint(panel,dark);
                Paint(At(0,0,620,4),cyan);
                Caption(At(32,20,444,51),"鲸歌  /  AI 指挥",titleFace,Color.white);
                if(Press(At(502,23,86,42),"关闭",closeFace,false)) { DismissPanel(); return; }
                Paint(At(32,83,556,1),new Color(.22f,.32f,.39f));
                if(Online.Provider==null)
                {
                    Caption(At(32,105,556,120),OfflineNotice,bodyFace,muted);
                    return;
                }
                if(!ready)
                {
                    Caption(At(32,105,556,120),status,bodyFace,muted);
                    if(Press(At(32,255,556,56),"重新检查前置模组",actionFace,true)) Guard(Bind);
                    return;
                }
                if(connected)
                {
                    Caption(At(32,105,556,54),"DeepSeek 连接成功",titleFace,cyan);
                    Caption(At(32,164,556,40),liveHive ? "改造体据点仅在潜行暴露开战或最终战时联网。" : challengeDraft==true || AnyLive ?
                        "已就绪，鲸歌将在所选地区的最终战接管敌方。" :
                        "在难度选择页开启「流窜AI指挥」即可。",bodyFace,Color.white);
                    Caption(At(32,204,556,38),HiveAvailable ? "密钥仅在本次游戏中有效。" : $"密钥仅本次有效。{hiveHint}。",helpFace,muted);
                    if(Press(At(32,255,172,56),"断开连接",closeFace,false))
                    { Disconnect(); keyInput=connectionError=""; liveHive=false; focusKey=true; RefreshChallenge(); }
                    else if(HiveAvailable && Press(At(218,255,186,56),HiveButton,closeFace,liveHive)) ToggleHive();
                    else if(Press(HiveAvailable ? At(418,255,170,56) : At(218,255,370,56),"完成",actionFace,true)) DismissPanel();
                    return;
                }
                bool busy=probe!=null;
                Caption(At(32,96,556,40),"DeepSeek API 密钥",bodyFace,Color.white);
                if(!HiveAvailable) Caption(At(240,96,348,40),hiveHint,helpFace,muted);
                Rect field=At(32,143,556,58);
                const string control="NightRunRatDirector.Key";
                bool focused=GUI.GetNameOfFocusedControl()==control;
                Paint(field,focused && !busy ? cyan : new Color(.37f,.49f,.58f));
                Paint(At(34,145,552,54),new Color(.025f,.047f,.08f));
                bool enter=!busy && focused && e.type==UnityEngine.EventType.KeyDown &&
                           (e.keyCode==KeyCode.Return || e.keyCode==KeyCode.KeypadEnter);
                if(enter) e.Use();
                if(!busy)
                {
                    GUI.SetNextControlName(control);
                    var entered=GUI.PasswordField(field,keyInput,'●',256,keyFace);
                    if(entered!=keyInput) { keyInput=entered; connectionError=""; }
                    if(focusKey && e.type==UnityEngine.EventType.Repaint)
                    { GUI.FocusControl(control);focusKey=false; }
                }
                else Caption(At(48,145,516,54),"正在验证密钥…",bodyFace,muted);
                string hint=busy ? "请稍候，最多等待 10 秒。" :
                    connectionError.Length>0 ? connectionError : "仅本次游戏有效。确认将发送一次简短请求，可能计费。";
                Caption(At(32,208,556,38),hint,helpFace,connectionError.Length>0 ? new Color(1,.65f,.57f) : muted);
                bool press=Press(At(32,255,556,56),busy ? "连接中…" : "确认连接",actionFace,true,!busy && keyInput.Length>0);
                if(press || enter) ConfirmKey(Connect);
            }
            finally { GUI.color=old; GUI.depth=depth; }
        }
    }
}

