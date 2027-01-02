using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Shredmancer.Tab
{
    // The window of your computer for choosing a file. The game waits while it's open.
    public static class TabFilePicker
    {
        const string LastFolder = "Tab import folder"; // in PlayerPrefs

        // The file's full path, or null if you changed your mind.
        public static string Ask()
        {
            string path = Open("Import a Guitar Pro tab", PlayerPrefs.GetString(LastFolder, ""));
            if (string.IsNullOrEmpty(path)) return null;
            PlayerPrefs.SetString(LastFolder, Path.GetDirectoryName(path));
            return path;
        }

#if UNITY_EDITOR
        static string Open(string title, string folder) => UnityEditor.EditorUtility.OpenFilePanel(title, folder, "gp,gpx,gp5,gp4,gp3");
#elif UNITY_STANDALONE_WIN
        // Windows' own struct, see OPENFILENAMEW.
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct OpenFileName
        {
            public int size;
            public IntPtr owner, instance;
            public string filter;
            public IntPtr customFilter;
            public int customFilterLength, filterIndex;
            public IntPtr file;
            public int fileLength;
            public IntPtr fileTitle;
            public int fileTitleLength;
            public string folder, title;
            public int flags;
            public short fileOffset, fileExtension;
            public string defaultExtension;
            public IntPtr customData, hook;
            public string templateName;
            public IntPtr reserved;
            public int reservedNumber, flagsEx;
        }

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetOpenFileNameW")]
        static extern bool GetOpenFileName(ref OpenFileName dialog);

        [DllImport("user32.dll")]
        static extern IntPtr GetActiveWindow();

        static string Open(string title, string folder)
        {
            const int Length = 2048;
            const int MustExist = 0x1000 | 0x800, KeepWorkingFolder = 0x8, HideReadOnly = 0x4;
            IntPtr file = Marshal.AllocHGlobal(Length * 2);
            try
            {
                Marshal.WriteInt16(file, 0); // no name filled in
                var dialog = new OpenFileName
                {
                    size = Marshal.SizeOf<OpenFileName>(), owner = GetActiveWindow(), filter = "Guitar Pro tabs\0*.gp;*.gpx;*.gp5;*.gp4;*.gp3\0\0",
                    file = file, fileLength = Length, folder = folder == "" ? null : folder, title = title, flags = MustExist | KeepWorkingFolder | HideReadOnly
                };
                return GetOpenFileName(ref dialog) ? Marshal.PtrToStringUni(file) : null;
            }
            finally
            {
                Marshal.FreeHGlobal(file);
            }
        }
#else
        static string Open(string title, string folder) => throw new PlatformNotSupportedException("the game can only open your files on Windows for now");
#endif
    }
}
