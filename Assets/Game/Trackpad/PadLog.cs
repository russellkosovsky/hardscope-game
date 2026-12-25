using System;
using System.IO;
using UnityEngine;

namespace Hardscope
{
    /// <summary>trackpad.log next to the save data: enough to tell from a distance why a pad misbehaves. Holds device facts and mode changes, never what was done with them.</summary>
    public static class PadLog
    {
        const int Keep = 64 * 1024; static string _path; static bool _broken;
        public static string FilePath => _path ??= Path.Combine(Application.persistentDataPath, "trackpad.log");
        public static void Write(string line)
        {
            if (_broken) return;
            try
            {
                var file = new FileInfo(FilePath); if (file.Exists && file.Length > Keep * 2) { var all = File.ReadAllText(FilePath); File.WriteAllText(FilePath, all.Substring(all.Length - Keep)); }
                File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}  {line}\n");
            }
            catch (Exception e) { _broken = true; Debug.LogWarning("trackpad.log cannot be written: " + e.Message); }
        }
    }
}
