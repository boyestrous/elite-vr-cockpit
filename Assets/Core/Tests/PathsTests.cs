using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using EVRC.Core;
using NUnit.Framework;
using UnityEngine;

public class PathsTests
{
    private string bindingsFolder;
    private string controlSchemesFolder;

    [SetUp]
    public void Setup()
    {
        string root = Path.Combine(Application.temporaryCachePath, "PathsTests");
        bindingsFolder = Path.Combine(root, "Bindings");
        controlSchemesFolder = Path.Combine(root, "ControlSchemes");
        Directory.CreateDirectory(bindingsFolder);
        Directory.CreateDirectory(controlSchemesFolder);
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(Path.GetDirectoryName(bindingsFolder), true);
    }

    private string FindWith(string presetName, params string[] files)
    {
        foreach (string file in files) File.WriteAllText(Path.Combine(bindingsFolder, file), "");
        return Path.GetFileName(Paths.FindBindingsFile(bindingsFolder, controlSchemesFolder, presetName));
    }

    [Test]
    public void FindBindingsFile_Returns_HighestVersion()
    {
        Assert.AreEqual("Custom.4.2.binds", FindWith("Custom", "Custom.3.0.binds", "Custom.4.2.binds", "Custom.4.1.binds"));
        Assert.AreEqual("Custom.4.10.binds", FindWith("Custom", "Custom.4.10.binds"));
    }

    [Test]
    public void FindBindingsFile_Ignores_OtherPresetsAndBackups()
    {
        Assert.AreEqual("Custom.4.0.binds",
            FindWith("Custom", "Custom.4.0.binds", "Custom2.4.2.binds", "Custom.4.2.binds.backup", "My.Custom.4.2.binds"));
    }

    [Test]
    public void FindBindingsFile_FallsBack_ToBuiltInPreset()
    {
        File.WriteAllText(Path.Combine(controlSchemesFolder, "KeyboardMouseOnly.binds"), "");

        Assert.AreEqual("KeyboardMouseOnly.binds", FindWith("KeyboardMouseOnly"));
    }

    [Test]
    public void FindBindingsFile_ReturnsNull_WhenNothingMatches()
    {
        Assert.IsNull(Paths.FindBindingsFile(bindingsFolder, null, "Custom"));
        Assert.IsNull(Paths.FindBindingsFile(Path.Combine(bindingsFolder, "missing"), controlSchemesFolder, "Custom"));
    }

    [TestCase("", new[] { "Custom" })]
    [TestCase("Custom", new[] { "Custom" })]
    [TestCase("EVRC\r\nEVRC\r\nEVRC\r\nEVRC", new[] { "EVRC" })]
    [TestCase("GenericJoystick\nCustom\nKeyboardMouseOnly\nKeyboardMouseOnly", new[] { "Custom", "GenericJoystick", "KeyboardMouseOnly" })]
    public void ParseStartPreset_Puts_ShipPresetFirst(string content, string[] expected)
    {
        CollectionAssert.AreEqual(expected, Paths.ParseStartPreset(content));
    }

    [Test]
    public void BindingsTemplate_Version_MatchesFileName()
    {
        XElement root = XDocument.Load(Paths.BindingsTemplatePath).Root;

        Assert.AreEqual(
            Path.GetFileName(Paths.BindingsTemplatePath),
            $"{root.Attribute("PresetName").Value}.{root.Attribute("MajorVersion").Value}.{root.Attribute("MinorVersion").Value}.binds");
    }

    [Test]
    public void BindingsTemplate_Buttons_AreAllRecognized()
    {
        List<string> unrecognized = XDocument.Load(Paths.BindingsTemplatePath).Root.Elements()
            .Where(element => element.Element("Primary") != null)
            .Select(element => element.Name.LocalName)
            .Where(name => !System.Enum.IsDefined(typeof(EDControlButton), name))
            .ToList();

        CollectionAssert.IsEmpty(unrecognized);
    }

    // Assets store EDControlButton as an integer, so existing values must never move
    [TestCase(EDControlButton.YawLeftButton, 1)]
    [TestCase(EDControlButton.ExplorationSAAShowHelp, 268)]
    [TestCase(EDControlButton.HumanoidConflictContextualUIButton, 322)]
    public void EDControlButton_Values_AreStable(EDControlButton button, int value)
    {
        Assert.AreEqual(value, (int)button);
    }
}
