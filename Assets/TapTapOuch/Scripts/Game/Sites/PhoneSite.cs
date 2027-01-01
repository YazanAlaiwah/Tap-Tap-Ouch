using System;
using UnityEngine;

namespace TapTapOuch
{
    /// <summary>The app on a phone, and the game in the Unity editor.</summary>
    public sealed class PhoneSite : Site
    {
        public override bool InBrowser => false;
        public override bool Vibrates => true;
        public override bool CanClose => true;

        // Only until the release, see TestLevels.
        public override bool HasTestLevels => true;

        public override void Share(string text, Action copied)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // The share menu of the phone.
            using var send = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
            using AndroidJavaObject typed = send.Call<AndroidJavaObject>("setType", "text/plain");
            using AndroidJavaObject filled = send.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text);
            using var intents = new AndroidJavaClass("android.content.Intent");
            using AndroidJavaObject menu = intents.CallStatic<AndroidJavaObject>("createChooser", send, "Tap Tap Ouch");
            UnityEngine.Android.AndroidApplication.currentActivity.Call("startActivity", menu);
#else
            GUIUtility.systemCopyBuffer = text;
            copied();
#endif
        }
    }
}
