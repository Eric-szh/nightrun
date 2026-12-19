using System;
using NightRunRatDirector;
using UnityEngine.Networking;

namespace NightRun.DirectorOnline
{
    public sealed class Extension : IMod
    {
        readonly Transport transport = new Transport();
        public void Init(ModManifest manifest) { }
        public void OnEnable() => Online.Attach(transport);
        public void OnDisable() => Online.Detach(transport);
    }

    internal sealed class Transport : ICommandTransport
    {
        string key, pending;
        public void Reset() => key = pending = null;
        public void AcceptProbe()
        {
            key = pending ?? throw new InvalidOperationException("No pending probe");
            pending = null;
        }
        public ICommandReply Send(byte[] body, string probeKey, Action<string> progress)
        {
            pending = probeKey;
            return new Reply(probeKey ?? key ?? throw new InvalidOperationException("Disconnected"), body, progress);
        }
    }

    internal sealed class Reply : ICommandReply
    {
        readonly UnityWebRequest request;
        readonly UnityWebRequestAsyncOperation operation;
        public bool Done => operation.isDone;
        public long Code => request.responseCode;
        public bool Success => request.result == UnityWebRequest.Result.Success;
        public string Text => request.downloadHandler.text;

        internal Reply(string key, byte[] bytes, Action<string> stage)
        {
            stage?.Invoke("创建网络请求");
            request = new UnityWebRequest("https://api.deepseek.com/chat/completions", "POST");
            try
            {
                stage?.Invoke("设置请求体");
                request.downloadHandler = new DownloadHandlerBuffer();
                request.uploadHandler = new UploadHandlerRaw(bytes);
                stage?.Invoke("设置请求参数");
                request.redirectLimit = 0;
                request.timeout = 10;
                request.SetRequestHeader("Content-Type", "application/json");
                stage?.Invoke("设置认证头");
                request.SetRequestHeader("Authorization", "Bearer " + key);
                stage?.Invoke("提交网络请求");
                operation = request.SendWebRequest();
                if (operation == null) throw new InvalidOperationException();
            }
            catch
            {
                request.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            if (!operation.isDone) request.Abort();
            request.Dispose();
        }
    }
}
