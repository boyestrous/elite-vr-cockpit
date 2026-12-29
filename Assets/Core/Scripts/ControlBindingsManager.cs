using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using JetBrains.Annotations;
using UnityEngine;
using Valve.VR;

namespace EVRC.Core
{
    public class ControlBindingsManager : MonoBehaviour
    {
        public ControlBindingsState controlBindingsState;
        [Description("Event when the bindings have been loaded, NOT when the bindings file has changed.")]
        public GameEvent eliteBindingsLoadedEvent;

        private FileSystemWatcher bindsFileWatcher;
        private FileSystemWatcher startPresetFileWatcher;

        private string bindingsFile;
        private string bindingsPath;
        private bool usesCustomPath;

        private void OnEnable()
        {
            _ = CoreUtils.DelayAndExecute(Reload, 1);
        }

        public void Reload()
        {
            LoadControlBindings();
            WatchControlBindings();
            eliteBindingsLoadedEvent.Raise();
        }

        private void SetBindingsFile()
        {
            bindingsFile = Paths.ControlBindingsPath;
            bindingsPath = Paths.CustomBindingsFolder;
            controlBindingsState.bindingsFilePath = bindingsFile;
            controlBindingsState.bindingsFileName = Path.GetFileName(bindingsFile);
            controlBindingsState.startPresetFileName = Paths.StartPresetPath;
            controlBindingsState.startPreset = Paths.BindingNameFromStartPreset;
        }
        /// <summary>
        /// Overload for setting a custom path (mostly for testing)
        /// </summary>
        /// <param name="path"></param>
        internal void SetBindingsFile(string path)
        {
            usesCustomPath = true;
            bindingsFile = path;
            bindingsPath = Path.GetDirectoryName(bindingsFile);
        }


        /**
         * Read the user's Custom.X.0.binds and parse the control bindings from it
         */
        public void LoadControlBindings()
        {
            // Look again on every load. The preset or the newest file may have changed.
            if (!usesCustomPath) SetBindingsFile();

            if (string.IsNullOrEmpty(bindingsFile))
            {
                controlBindingsState.buttonBindings.Clear();
                controlBindingsState.ready = false;
                Debug.LogWarning($"No Elite Dangerous bindings were found in {bindingsPath}. "
                    + "Press \"Use Default?\" on the Bindings tab, or save your controls in the game's options and press \"Check Again\".");
                return;
            }

            Debug.LogFormat($"Reading keyboard bindings from {bindingsFile}");

            controlBindingsState.buttonBindings.Clear();
            controlBindingsState.buttonBindings = EDControlBindingsUtils.ParseFile(bindingsFile);
            controlBindingsState.ready = true;
        }



        /**
         * Watch for changes to the user's bindings files
         */
        private void WatchControlBindings()
        {
            UnwatchControlBindings();

            // The folder doesn't exist until controls are first saved. LoadControlBindings has already warned about it.
            if (!Directory.Exists(bindingsPath)) return;

            Debug.LogFormat($"Watching for changes to control bindings in {bindingsPath}");

            // Watch *.binds
            bindsFileWatcher = new FileSystemWatcher
            {
                Path = bindingsPath,
                NotifyFilter = NotifyFilters.LastWrite,
                Filter = "*.binds"
            };
            bindsFileWatcher.Created += OnBindsChange;
            bindsFileWatcher.Changed += OnBindsChange;
            bindsFileWatcher.EnableRaisingEvents = true;

            // Watch StartPreset.start
            startPresetFileWatcher = new FileSystemWatcher
            {
                Path = bindingsPath,
                NotifyFilter = NotifyFilters.LastWrite,
                Filter = "StartPreset*.start"
            };
            startPresetFileWatcher.Created += OnBindsChange;
            startPresetFileWatcher.Changed += OnBindsChange;
            startPresetFileWatcher.EnableRaisingEvents = true;
        }

        /**
         * *.binds file change event
         */
        private void OnBindsChange(object sender, FileSystemEventArgs e)
        {
            controlBindingsState.ready = false;
            LoadControlBindings();
            controlBindingsState.gameEvent.Raise();
            
        }

        /**
         * Cleanup the bindings file watchers
         */
        private void UnwatchControlBindings()
        {
            if (bindsFileWatcher != null)
            {
                bindsFileWatcher.EnableRaisingEvents = false;
                bindsFileWatcher.Dispose();
                bindsFileWatcher = null;
            }

            if (startPresetFileWatcher == null) return;

            startPresetFileWatcher.EnableRaisingEvents = false;
            startPresetFileWatcher.Dispose();
            startPresetFileWatcher = null;
        }
    }
}