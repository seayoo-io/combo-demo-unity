#if UNITY_STANDALONE
using System;
using UnityEngine;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot
    {
        bool browserOpen;
        float browserWatchUntil;
        DesktopTicketLog desktopLog;

        // Standalone opens its own Unity canvas. A load callback can arrive before the
        // user closes it, and ManageAccount / ContactSupport have no close callback.
        void WatchDesktopPanel()
        {
            browserWatchUntil = Time.unscaledTime + 60;
            ResetInput();
        }

        bool DesktopPanelActive()
        {
            if (!online || classic || (!browserOpen && Time.unscaledTime >= browserWatchUntil)) return false;
            // The SDK's WebView component is internal. Track the instantiated SDK prefab,
            // including its loading / error screen, independently of page callbacks.
            bool visible = GameObject.Find("ComboWebView(Clone)") != null;
            if (visible == browserOpen) return visible;
            browserOpen = visible;
            Track(visible ? "SDK 网页打开，暂停冒险输入" : "SDK 网页关闭，恢复冒险输入");
            if (Playing) Go(Page.Pause);
            hits.Clear();
            ResetInput();
            if (!visible) browserWatchUntil = 0;
            return true;
        }
    }

    // The bundled desktop SDK logs its single-use web tickets via Debug.Log.
    // Keep the original handler, severity, exceptions and unrelated test messages intact.
    internal sealed class DesktopTicketLog : ILogHandler, IDisposable
    {
        readonly ILogHandler original;
        public DesktopTicketLog()
        {
            original = Debug.unityLogger.logHandler;
            Debug.unityLogger.logHandler = this;
        }

        public void Dispose()
        {
            if (ReferenceEquals(Debug.unityLogger.logHandler,this))
                Debug.unityLogger.logHandler = original;
        }

        public void LogException(Exception exception, UnityEngine.Object context) =>
            original.LogException(exception,context);

        public void LogFormat(LogType type, UnityEngine.Object context, string format, params object[] args)
        {
            if (format=="{0}" && args.Length==1 && args[0] is string line && line.StartsWith("[ComboSDK]",StringComparison.Ordinal)
                && (line.Contains("CreateComplainTicket success:") || line.Contains("complain url:") ||
                    line.Contains("CreateGiftCodeTicket success:") || line.Contains("giftCode url:")))
            {
                original.LogFormat(type,context,"{0}","[ComboSDK] Web ticket created (redacted)");
                return;
            }
            original.LogFormat(type,context,format,args);
        }
    }
}
#endif
