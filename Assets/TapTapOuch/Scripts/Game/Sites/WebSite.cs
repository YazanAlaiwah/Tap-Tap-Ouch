using System;
using System.Runtime.InteropServices;
using Unity.Scripting.LifecycleManagement;

namespace TapTapOuch
{
    /// <summary>What is the same on every web site. A site only says what is different there, like its ads or the address of the game.</summary>
    public abstract class WebSite : Site
    {
        public override bool InBrowser => true;
        public override bool Vibrates => false;
        public override bool CanClose => false;
        public override bool HasTestLevels => false;

#if UNITY_WEBGL && !UNITY_EDITOR
        // What Share.jslib answers when it could only copy.
        const int Copied = 1;

        delegate void Answer(int how);

        [NoAutoStaticsCleanup]
        static Action onCopied;

        [DllImport("__Internal")]
        static extern void TapTapOuchShare(string text, Answer done);

        [AOT.MonoPInvokeCallback(typeof(Answer))]
        static void Done(int how)
        {
            if (how == Copied) onCopied?.Invoke();
        }

        public override void Share(string text, Action copied)
        {
            onCopied = copied;
            TapTapOuchShare(text, Done);
        }
#else
        public override void Share(string text, Action copied)
        {
            UnityEngine.GUIUtility.systemCopyBuffer = text;
            copied();
        }
#endif
    }
}
