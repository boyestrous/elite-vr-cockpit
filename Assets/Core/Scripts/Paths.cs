using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace EVRC.Core
{
    public static class Paths
    {
        private static string _appDataPath;
        public static string AppDataPath
        {
            get
            {
                if (_appDataPath == null)
                {
                    var LocalAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    _appDataPath = Path.Combine(LocalAppData, "Frontier Developments", "Elite Dangerous");
                }

                return _appDataPath;
            }
        }

        private static string _saveDataPath;

        public static string SaveDataPath
        {
            get
            {
                if (_saveDataPath == null)
                {
                    var savedGamesDir = WindowsUtilities.GetKnownFolderPath(WindowsUtilities.KnownFolderId.SavedGames, WindowsUtilities.KnownFolderFlag.DONT_VERIFY);
                    _saveDataPath = Path.Combine(savedGamesDir, "Frontier Developments", "Elite Dangerous");
                }

                return _saveDataPath;
            }
        }

        public static string GraphicsConfigurationOverridePath
            => Path.Combine(AppDataPath, "Options", "Graphics", "GraphicsConfigurationOverride.xml");
        public static string CustomBindingsFolder
            => Path.Combine(AppDataPath, "Options", "Bindings");

        public static string BindingsBackupFolder => GetOrCreateBindingsBackupFolder();

        private static string GetOrCreateBindingsBackupFolder()
        {
            string tempBackupPath = Path.Combine(CustomBindingsFolder, "backup_binds");

            // Ensure the backup folder exists
            if (!Directory.Exists(tempBackupPath))
            {
                Directory.CreateDirectory(tempBackupPath);
            }
            return tempBackupPath;
        }
        public static string StartPresetPath
            => GetFirstValidStartPresetPath();

        private static string GetFirstValidStartPresetPath()
        {
            string returnStartPresetPath = "";

            if (startPresetPaths.Count == 0)
            {
                // Seed the path list if empty
                startPresetPaths.Add(Path.Combine(CustomBindingsFolder, "StartPreset.4.start"));
                startPresetPaths.Add(Path.Combine(CustomBindingsFolder, "StartPreset.start"));
            }

            // Find the first valid entry and return it.
            foreach (var startPresetPath in startPresetPaths)
            {
                if (File.Exists(startPresetPath))
                {
                    return startPresetPath;
                }
            }

            Debug.LogError("Could not find valid path for StartPreset");
            return returnStartPresetPath;
        }

        public static string githubUrl = "https://github.com/boyestrous/elite-vr-cockpit/issues/new";
        public static string SteamVRConfigPath = @"C:\Program Files (x86)\Steam\config\steamvr.vrsettings";

        public static string ExportedLogFolderPath = Path.Combine(Application.persistentDataPath, "Exported Logs");

        public static string ExportedLogFileName = Path.Combine(ExportedLogFolderPath, "ExportedLogs_"+ DateTime.Now.ToString("yyyyMMdd_HHmmss")+".log");

        public static string BindingNameFromStartPreset
            => GetBindingNamesFromStartPresetFile()[0];

        private static List<string> GetBindingNamesFromStartPresetFile()
        {
            string path = StartPresetPath;
            return ParseStartPreset(File.Exists(path) ? File.ReadAllText(path) : "");
        }

        /// <summary>
        /// Lists the presets named in a StartPreset file, in the order we should look for them.
        /// </summary>
        /// <remarks>
        /// StartPreset.4.start has one preset per line: General, Ship, SRV, On Foot. The lines can differ.
        /// The overlay reads a single file, so the ship preset goes first. StartPreset.start has one line.
        /// </remarks>
        internal static List<string> ParseStartPreset(string content)
        {
            List<string> names = (content ?? "")
                .Split('\n')
                .Select(line => line.Trim())
                .Where(line => line != "")
                .ToList();

            if (names.Count == 0) return new List<string> { "Custom" };
            if (names.Count > 1) names.Insert(0, names[1]);

            return names.Distinct().ToList();
        }

        public static string DesktopUIDocumentsPath
            => Path.Combine(Application.dataPath, "Desktop");

        public static string StatusFilePath
            => Path.Combine(SaveDataPath, "Status.json");

        public static string OverlayStatePath
            => CockpitStatePath();

        public static string OverlayStateTemplatePath = Path.Combine(Application.dataPath, "Documentation", "SavedState_Template.json");

        public static int currentOverlayFileVersion = 5;

        private static string OverlayStateFileNameWithoutExtension = "SavedState";
        public static string OverlayStateFileName => CockpitStateFileName();

        private static string CockpitStateFileName()
        {
            string filename = OverlayStateFileNameWithoutExtension + ".json";
            #if UNITY_EDITOR
                filename = OverlayStateFileNameWithoutExtension + "_Editor.json";
            #endif

            return filename;
        }

        public static string CockpitStatePath()
        {
            string overlayStateFilePath = Path.Combine(Application.persistentDataPath, OverlayStateFileName);


            return overlayStateFilePath;
        }

        public static string BindingsTemplatePath = Path.Combine(Application.dataPath, "Documentation", "EVRC.4.2.binds");

        public static string ControlBindingsPath
            => GetFirstValidControlBindingsPath();

        /// <summary>
        /// The game's built-in presets. Only known once Elite Dangerous is running.
        /// </summary>
        public static string ControlSchemesFolder;

        public static string GetFirstValidControlBindingsPath()
        {
            foreach (string presetName in GetBindingNamesFromStartPresetFile())
            {
                string bindingsPath = FindBindingsFile(CustomBindingsFolder, ControlSchemesFolder, presetName);
                if (bindingsPath != null) return bindingsPath;
            }

            Debug.LogError("Could not find valid path for controlBindings;");
            return "";
        }

        /// <summary>
        /// Finds the file for a preset: the highest {preset}.{major}.{minor}.binds in the user's folder,
        /// otherwise the built-in {preset}.binds.
        /// </summary>
        /// <remarks>
        /// The game leaves the old file behind when it moves to a new version, so older files are out of date.
        /// </remarks>
        internal static string FindBindingsFile(string customFolder, string controlSchemesFolder, string presetName)
        {
            if (Directory.Exists(customFolder))
            {
                var fileNamePattern = new Regex("^" + Regex.Escape(presetName) + @"\.(\d+)\.(\d+)\.binds$", RegexOptions.IgnoreCase);

                string newest = Directory.GetFiles(customFolder)
                    .Select(path => (path, match: fileNamePattern.Match(Path.GetFileName(path))))
                    .Where(file => file.match.Success)
                    .OrderByDescending(file => int.Parse(file.match.Groups[1].Value))
                    .ThenByDescending(file => int.Parse(file.match.Groups[2].Value))
                    .Select(file => file.path)
                    .FirstOrDefault();

                if (newest != null) return newest;
            }

            if (string.IsNullOrEmpty(controlSchemesFolder)) return null;

            string builtIn = Path.Combine(controlSchemesFolder, presetName + ".binds");
            return File.Exists(builtIn) ? builtIn : null;
        }

        public static HashSet<string> startPresetPaths = new HashSet<string>();

    }  
}
