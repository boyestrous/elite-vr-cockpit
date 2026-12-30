using EVRC.Core.Overlay;
using NUnit.Framework;
using UnityEngine;

public class OverlayStereoViewTests
{
    private static readonly Vector3 Head = new Vector3(0.1f, 1.2f, -0.05f);
    private static readonly Vector3 LeftEye = Head + new Vector3(-0.032f, 0f, 0.01f);
    private static readonly Vector3 RightEye = Head + new Vector3(0.032f, 0f, 0.01f);
    private static readonly Vector3 Center = new Vector3(0.35f, 0.8f, 0.4f);
    private const float Radius = 0.1f;

    private static OverlayStereoView CreateView()
    {
        Assert.IsTrue(OverlayStereoView.TryCreate(Center, Radius, Head, Vector3.up, 0.064f, out var view));
        return view;
    }

    private static Vector3 Project(OverlayStereoView view, Vector3 eye, Vector3 point)
    {
        var clip = view.GetProjectionMatrix(eye) * (view.GetViewMatrix(eye) * new Vector4(point.x, point.y, point.z, 1f));
        return new Vector3(clip.x / clip.w, clip.y / clip.w, clip.z / clip.w);
    }

    [Test]
    public void OverlayCorners_FillThePicture_ForBothEyes()
    {
        var view = CreateView();
        foreach (var eye in new[] { LeftEye, RightEye })
        {
            foreach (var x in new[] { -1f, 1f })
            {
                foreach (var y in new[] { -1f, 1f })
                {
                    var corner = view.center + (view.right * x + view.up * y) * view.halfSize;
                    var p = Project(view, eye, corner);
                    Assert.AreEqual(x, p.x, 1e-3f);
                    Assert.AreEqual(y, p.y, 1e-3f);
                }
            }
        }
    }

    [Test]
    public void DrawnPoint_LinesUpWithRealPoint_ForBothEyes()
    {
        var view = CreateView();
        var point = Center + new Vector3(0.02f, 0.05f, -0.06f);
        foreach (var eye in new[] { LeftEye, RightEye })
        {
            var p = Project(view, eye, point);
            var onOverlay = view.center + (view.right * p.x + view.up * p.y) * view.halfSize;
            var difference = (onOverlay - eye).normalized - (point - eye).normalized;
            Assert.Less(difference.magnitude, 1e-3f);
        }
    }

    [Test]
    public void NearPoint_IsShiftedBetweenEyes_AsIfInFrontOfTheOverlay()
    {
        var view = CreateView();
        var near = view.center - view.forward * 0.08f;
        var far = view.center + view.forward * 0.08f;
        Assert.Greater(Project(view, LeftEye, near).x, Project(view, RightEye, near).x);
        Assert.Less(Project(view, LeftEye, far).x, Project(view, RightEye, far).x);
    }

    [Test]
    public void WholeObject_FitsInThePicture_ForBothEyes()
    {
        var view = CreateView();
        foreach (var eye in new[] { LeftEye, RightEye })
        {
            for (var a = 0; a < 360; a += 10)
            {
                for (var b = -90; b <= 90; b += 10)
                {
                    var ra = a * Mathf.Deg2Rad;
                    var rb = b * Mathf.Deg2Rad;
                    var onSphere = new Vector3(Mathf.Cos(rb) * Mathf.Cos(ra), Mathf.Sin(rb), Mathf.Cos(rb) * Mathf.Sin(ra));
                    var p = Project(view, eye, Center + onSphere * Radius);
                    Assert.LessOrEqual(Mathf.Abs(p.x), 1f);
                    Assert.LessOrEqual(Mathf.Abs(p.y), 1f);
                    Assert.LessOrEqual(Mathf.Abs(p.z), 1f);
                }
            }
        }
    }

    [Test]
    public void ObjectStraightBelowTheHead_StillWorks()
    {
        Assert.IsTrue(OverlayStereoView.TryCreate(Head + Vector3.down, Radius, Head, Vector3.up, 0.064f, out var view));
        Assert.AreEqual(1f, view.right.magnitude, 1e-3f);
        Assert.AreEqual(1f, view.up.magnitude, 1e-3f);
    }

    [Test]
    public void HeadInsideTheObject_IsNotShown()
    {
        Assert.IsFalse(OverlayStereoView.TryCreate(Head + Vector3.forward * 0.05f, Radius, Head, Vector3.up, 0.064f, out _));
    }
}
