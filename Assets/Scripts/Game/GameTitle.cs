using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Arena
{
    /// The game's name, and putting it on the built game's window. Unity's own product name stays the old "Top-Down Arena" on purpose: Unity
    /// keeps settings (PlayerPrefs) and saves (persistentDataPath) under it, so changing it would leave everyone's profiles and runs behind.
    static class GameTitle
    {
        public const string Name = "Vector Sector: Arena";

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool SetWindowText(IntPtr window, string title);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Apply()
        {
            var w = FindWindow("UnityWndClass", Application.productName);
            if (w != IntPtr.Zero)
                SetWindowText(w, Name);
        }
#endif
    }
}
