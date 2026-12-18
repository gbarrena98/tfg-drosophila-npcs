using System;
using UnityEngine;

namespace NpcLab.Runtime
{
    internal static class StudyPlayer
    {
        // The GUI and normal game sessions never use this path.
        public static bool TryRun()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "--pec4-study");
            if (i < 0) return false;
            try
            {
                if (Application.isEditor || i + 2 >= args.Length) throw new ArgumentException("Expected a Player, cases.csv and a new output folder.");
                string hardware = "Unity Player " + Application.unityVersion + ", " + SystemInfo.operatingSystem
                    + ", " + SystemInfo.processorType + ", logical processors " + SystemInfo.processorCount
                    + ", RAM (MB) " + SystemInfo.systemMemorySize + ", runtime " + Environment.Version
                    + ", batchmode, graphics " + SystemInfo.graphicsDeviceType;
                Study.Run(args[i+1], args[i+2], hardware, true);
                Debug.Log("PEC4 study completed.");
                Application.Quit(0);
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); }
            return true;
        }
    }
}
