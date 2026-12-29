using UnityEngine;
using UnityEngine.UIElements;
using NUnit.Framework;
using System.Reflection;
using UnityEngine.TestTools;
using System.Collections;
using EVRC.Core;

public class VjoyStateTests
{
    private VJoyState vJoyState;

    [SetUp]
    public void Setup()
    {
        vJoyState = ScriptableObject.CreateInstance<VJoyState>();
    }


    [Test]
    public void GetStatusText_ForEachVJoyStatus_IsNotUnknown()
    {
        foreach (VJoyStatus status in System.Enum.GetValues(typeof(VJoyStatus)))
        {
            vJoyState.vJoyStatus = status;
            string returnedStatus = vJoyState.GetStatusText();
            if (status != VJoyStatus.Unknown)
            {
                Assert.AreNotEqual("Unknown", returnedStatus);
            }
        }
    }

    [Test]
    public void GetHelpText_NotInstalled_TellsUserToInstall()
    {
        StringAssert.Contains("Install vJoy", VJoyState.GetHelpText(VJoyStatus.NotInstalled));
    }

    [Test]
    public void GetHelpText_ExistsForEveryProblemStatus()
    {
        foreach (VJoyStatus status in System.Enum.GetValues(typeof(VJoyStatus)))
        {
            bool isProblem = status != VJoyStatus.Unknown && status != VJoyStatus.Ready;
            Assert.AreEqual(isProblem, VJoyState.GetHelpText(status).Length > 0, status.ToString());
        }
    }
}
