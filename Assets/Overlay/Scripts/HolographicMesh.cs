using UnityEngine;
using UnityEngine.Rendering;
using Valve.VR;

namespace EVRC.Core.Overlay
{
    /// <summary>
    /// A holographic object with real depth. Shows any mesh, using this object's position, rotation and scale.
    /// </summary>
    /// <remarks>
    /// SteamVR overlays are always flat, so this draws the mesh once for each eye and gives SteamVR both pictures
    /// side by side. The overlay turns to face the headset while the pictures are redrawn from the new angle, which
    /// makes the object appear to stay still. The size and texture settings of HolographicBase aren't used here.
    /// </remarks>
    public class HolographicMesh : HolographicBase
    {
        private const string ShaderName = "Hidden/EVRC/HolographicMesh";
        private static readonly int EyePositionId = Shader.PropertyToID("_EyePosition");
        private static readonly int BufferId = Shader.PropertyToID("_HolographicMeshBuffer");
        // Same color as the mesh, but invisible. A black background would leave a dark outline.
        private static readonly Color Background = new Color(1f, 1f, 1f, 0f);

        [Tooltip("The shape to show. 1 unit in the mesh is 1 meter, multiplied by the scale of this object")]
        public Mesh mesh;
        [Tooltip("Width and height of the picture for each eye (in pixels)")]
        public int pxPerEye = 512;

        private RenderTexture renderTexture;
        private Material material;
        private CommandBuffer commands;

        protected override void Update()
        {
            if (OpenVR.Overlay == null)
            {
                // SteamVR was stopped, so the old handle won't work after a restart
                handle = OpenVR.k_ulOverlayHandleInvalid;
                return;
            }

            if (mesh == null || !HmdEyes.Refresh()) return;

            if (handle == OpenVR.k_ulOverlayHandleInvalid)
            {
                Init();
                var created = new OverlayUtils.OverlayHelper(handle);
                if (!created.Valid) return;
                created.SetFlag(VROverlayFlags.SideBySide_Parallel, true);
                created.SetInputMethod(VROverlayInputMethod.None);
            }

            var o = new OverlayUtils.OverlayHelper(handle);
            var center = transform.TransformPoint(mesh.bounds.center);
            var radius = Vector3.Scale(mesh.bounds.extents, transform.lossyScale).magnitude;
            var eyeSeparation = Vector3.Distance(HmdEyes.Left, HmdEyes.Right);

            if (!OverlayStereoView.TryCreate(center, radius, HmdEyes.HeadPosition, HmdEyes.HeadUp, eyeSeparation,
                    out var view))
            {
                // The player's head is inside the object
                o.Hide();
                return;
            }

            if (!Render(view)) return;

            o.SetColorWithAlpha(color);
            o.SetWidthInMeters(view.halfSize * 2f);
            o.SetFullTexture(renderTexture);
            o.SetTransformAbsolute(ETrackingUniverseOrigin.TrackingUniverseStanding,
                new SteamVR_Utils.RigidTransform(view.center, Quaternion.LookRotation(view.forward, view.up)));
            o.Show();
        }

        private bool Render(OverlayStereoView view)
        {
            if (!CreateResources()) return false;

            commands.Clear();
            commands.GetTemporaryRT(BufferId, pxPerEye * 2, pxPerEye, 24, FilterMode.Bilinear,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            commands.SetRenderTarget(BufferId);
            commands.ClearRenderTarget(true, true, Background);
            DrawEye(view, HmdEyes.Left, 0);
            DrawEye(view, HmdEyes.Right, pxPerEye);
            // SteamVR reads the texture directly, so it needs the finished image and not the antialiasing samples
            commands.Blit(BufferId, renderTexture);
            commands.ReleaseTemporaryRT(BufferId);

            var previous = RenderTexture.active;
            Graphics.ExecuteCommandBuffer(commands);
            RenderTexture.active = previous;
            return true;
        }

        private void DrawEye(OverlayStereoView view, Vector3 eyePosition, int x)
        {
            commands.SetViewport(new Rect(x, 0, pxPerEye, pxPerEye));
            commands.SetViewProjectionMatrices(view.GetViewMatrix(eyePosition), view.GetProjectionMatrix(eyePosition));
            commands.SetGlobalVector(EyePositionId, eyePosition);
            for (var i = 0; i < mesh.subMeshCount; i++)
            {
                commands.DrawMesh(mesh, transform.localToWorldMatrix, material, i, 0);
            }
        }

        private bool CreateResources()
        {
            if (material == null)
            {
                var shader = Shader.Find(ShaderName);
                if (shader == null)
                {
                    Debug.LogError($"Shader {ShaderName} is missing, so {gameObject.name} can't be shown");
                    enabled = false;
                    return false;
                }
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }

            if (commands == null)
            {
                commands = new CommandBuffer { name = "HolographicMesh" };
            }

            if (renderTexture == null)
            {
                renderTexture = new RenderTexture(pxPerEye * 2, pxPerEye, 0, RenderTextureFormat.ARGB32)
                {
                    name = key,
                    wrapMode = TextureWrapMode.Clamp
                };
            }

            return renderTexture.IsCreated() || renderTexture.Create();
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            if (renderTexture != null)
            {
                renderTexture.Release();
                Destroy(renderTexture);
                renderTexture = null;
            }

            if (material != null)
            {
                Destroy(material);
                material = null;
            }

            commands?.Release();
            commands = null;
        }

        protected override void OnDrawGizmosSelected()
        {
            if (mesh == null) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireMesh(mesh);
        }
    }
}
