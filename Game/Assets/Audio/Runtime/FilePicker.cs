using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Sora.Audio
{
    /// <summary>
    /// Native Windows file picker for choosing local music. Returns null when
    /// cancelled or on a non-Windows build.
    /// </summary>
    public static class FilePicker
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct OpenFileName
        {
            public int lStructSize;
            public IntPtr hwndOwner;
            public IntPtr hInstance;
            public string lpstrFilter;
            public string lpstrCustomFilter;
            public int nMaxCustFilter;
            public int nFilterIndex;
            public IntPtr lpstrFile;
            public int nMaxFile;
            public string lpstrFileTitle;
            public int nMaxFileTitle;
            public string lpstrInitialDir;
            public string lpstrTitle;
            public int flags;
            public short nFileOffset;
            public short nFileExtension;
            public string lpstrDefExt;
            public IntPtr lCustData;
            public IntPtr lpfnHook;
            public string lpTemplateName;
            public IntPtr pvReserved;
            public int dwReserved;
            public int flagsEx;
        }

        const int OFN_FILEMUSTEXIST = 0x00001000;
        const int OFN_PATHMUSTEXIST = 0x00000800;
        const int OFN_EXPLORER = 0x00080000;
        const int OFN_NOCHANGEDIR = 0x00000008;

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool GetOpenFileNameW(ref OpenFileName ofn);

        [DllImport("user32.dll")]
        static extern IntPtr GetActiveWindow();
#endif

        public static string OpenAudioFile(string title = "Choose music")
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            const int maxChars = 4096;
            IntPtr buffer = Marshal.AllocHGlobal(maxChars * 2);
            try
            {
                for (int i = 0; i < maxChars * 2; i++) Marshal.WriteByte(buffer, i, 0);

                var ofn = new OpenFileName
                {
                    lStructSize = Marshal.SizeOf(typeof(OpenFileName)),
                    hwndOwner = GetActiveWindow(),
                    lpstrFilter = "Audio files\0*.mp3;*.ogg;*.wav;*.aiff;*.aif\0All files\0*.*\0\0",
                    nFilterIndex = 1,
                    lpstrFile = buffer,
                    nMaxFile = maxChars,
                    lpstrTitle = title,
                    flags = OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_EXPLORER | OFN_NOCHANGEDIR,
                    lpstrDefExt = "mp3"
                };

                if (!GetOpenFileNameW(ref ofn)) return null;
                return Marshal.PtrToStringUni(buffer);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
#else
            Debug.LogWarning("[SoraMusic] The file picker is Windows-only in this build. " +
                             "Drop files into the custom music folder instead.");
            return null;
#endif
        }
    }
}
