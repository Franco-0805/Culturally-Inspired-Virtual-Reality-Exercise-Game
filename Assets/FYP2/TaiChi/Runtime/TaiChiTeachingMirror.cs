using System;
using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FYP2.TaiChi
{
    sealed class TaiChiTeachingMirror : IDisposable
    {
        const int PreviewLayer = 30;
        const float RenderInterval = 1f / 30f;
        const float StanceHoldSeconds = .15f;
        readonly Canvas panel;
        readonly TMP_Text label;
        readonly Transform stage;
        readonly Camera camera;
        readonly RenderTexture texture;
        readonly Material cueMaterial;
        readonly LineRenderer leftCue, rightCue;
        readonly TaiChiMirrorRig rig;
        readonly TrackingSample headSample = new();
        readonly TrackingSample leftSample = new();
        readonly TrackingSample rightSample = new();
        Vector3 anchor;
        Quaternion inverseAnchorYaw;
        float baselineHeight, stanceBlend, holdTime, nextRender, lastRender;
        bool heightCalibrated;
        float cameraBlend;
        Vector3 cameraLeft, cameraRight;
        Vector3 cameraLeftKnee = Vector3.forward, cameraRightKnee = Vector3.forward;
        float cameraLeftYaw, cameraRightYaw, cameraLeftPitch, cameraRightPitch;

        public bool StanceMatched { get; private set; }
        public bool HeadTrackingReady => heightCalibrated && headSample.Ready;
        public float HeadDrop { get; private set; }
        public float TargetHeadDrop { get; private set; }

        sealed class TrackingSample
        {
            const float ReacquisitionSeconds = .08f;
            const float LostTrackingGrace = .16f;
            const float IdleAfterSeconds = .32f;
            float receivedFor, missingFor;
            public Vector3 Position { get; private set; }
            public Quaternion Rotation { get; private set; }
            public bool Ready { get; private set; }

            public void Reset(Vector3 rest)
            {
                Position = rest;
                Rotation = Quaternion.identity;
                receivedFor = 0;
                missingFor = 0;
                Ready = false;
            }

            public void Step(bool tracked, Vector3 position, Quaternion rotation, float dt, Vector3? restPosition = null)
            {
                tracked = tracked && position.sqrMagnitude < 16f &&
                    Mathf.Abs(rotation.x) <= 1 && Mathf.Abs(rotation.y) <= 1 &&
                    Mathf.Abs(rotation.z) <= 1 && Mathf.Abs(rotation.w) <= 1;
                if (tracked)
                {
                    missingFor = 0;
                    receivedFor += dt;
                    if (receivedFor >= ReacquisitionSeconds) Ready = true;
                    if (!Ready) return;
                    float blend = 1 - Mathf.Exp(-dt * 18);
                    Position = Vector3.MoveTowards(Position, Vector3.Lerp(Position, position, blend), 3.5f * dt);
                    Rotation = Quaternion.RotateTowards(Rotation, Quaternion.Slerp(Rotation, rotation, blend), 430 * dt);
                }
                else
                {
                    receivedFor = 0;
                    missingFor += dt;
                    if (missingFor >= LostTrackingGrace) Ready = false;
                    if (restPosition.HasValue && missingFor >= IdleAfterSeconds)
                        Position = Vector3.Lerp(Position, restPosition.Value, 1 - Mathf.Exp(-dt * 4));
                }
            }
        }

        public static TaiChiTeachingMirror Create(Transform parent, TaiChiGuideRig guide, Camera viewer,
            TMP_FontAsset font, float cueRadius, GameObject playerAvatar = null)
        {
            Transform fallback = null;
            if (guide && guide.IsConfigured)
            {
                fallback = guide.viewLeftUpperArm;
                while (fallback.parent && fallback.parent != guide.transform) fallback = fallback.parent;
                if (fallback.parent != guide.transform) fallback = null;
            }
            var stage = new GameObject("Tai Chi mirror preview stage").transform;
            stage.SetParent(parent, false);
            // Keep the isolated preview outside the world camera's frustum without changing XR layers.
            stage.position = new Vector3(0, -500, 0);
            stage.gameObject.SetActive(false);
            var rig = playerAvatar ? TaiChiMirrorRig.Create(stage, playerAvatar.transform, false, PreviewLayer) : null;
            if (playerAvatar && rig == null)
                Debug.LogWarning($"The Tai Chi player avatar '{playerAvatar.name}' does not have a compatible bone mapping. Using the default preview.", parent);
            rig ??= TaiChiMirrorRig.Create(stage, fallback, true, PreviewLayer);
            if (rig != null) return new TaiChiTeachingMirror(parent, stage, rig, viewer, font, cueRadius);

            Object.Destroy(stage.gameObject);
            return null;
        }

        TaiChiTeachingMirror(Transform parent, Transform stage, TaiChiMirrorRig rig, Camera viewer,
            TMP_FontAsset font, float cueRadius)
        {
            this.stage = stage;
            this.rig = rig;

            var light = new GameObject("Tai Chi mirror fill").AddComponent<Light>();
            light.transform.SetParent(stage, false);
            light.transform.localPosition = new Vector3(.35f, 2.1f, 1.7f);
            light.type = LightType.Point;
            light.cullingMask = 1 << PreviewLayer;
            light.shadows = LightShadows.None;
            light.range = 5;
            light.intensity = 2;

            camera = new GameObject("Tai Chi mirror camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.SetParent(stage, false);
            camera.transform.localPosition = new Vector3(0, 1f, 3f);
            camera.transform.localRotation = Quaternion.LookRotation(Vector3.back);
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.cullingMask = 1 << PreviewLayer;
            camera.orthographic = true;
            camera.orthographicSize = 1.03f;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 5f;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.useOcclusionCulling = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.095f, .15f, .17f);
            texture = new RenderTexture(384, 480, 16) { name = "Tai Chi mirror image" };
            camera.targetTexture = texture;

            panel = GardenUI.Canvas("Tai Chi teaching mirror", parent, new Vector2(620, 810), .00135f, viewer, font);
            GardenUI.Box("Mirror frame", panel.transform, Vector2.zero, new Vector2(620, 810), GardenUI.Gold);
            GardenUI.Box("Mirror mat", panel.transform, Vector2.zero, new Vector2(608, 798), GardenUI.Ink);
            var screen = new GameObject("Mirror surface", typeof(RectTransform), typeof(RawImage));
            screen.transform.SetParent(panel.transform, false);
            var screenRect = (RectTransform)screen.transform;
            screenRect.anchoredPosition = new Vector2(0, -24);
            screenRect.sizeDelta = new Vector2(576, 720);
            var image = screen.GetComponent<RawImage>();
            image.texture = texture;
            image.uvRect = new Rect(1, 0, -1, 1);
            image.raycastTarget = false;
            label = GardenUI.Text("Mirror label", panel.transform, "", new Vector2(0, 360), new Vector2(565, 53), 34, font, GardenUI.Paper);
            cueMaterial = new Material(Shader.Find("Sprites/Default"));
            leftCue = MakeCue("Mirror left hand target", cueRadius);
            rightCue = MakeCue("Mirror right hand target", cueRadius);
            SetVisible(false);
        }

        LineRenderer MakeCue(string name, float radius)
        {
            var cue = new GameObject(name).AddComponent<LineRenderer>();
            cue.gameObject.layer = PreviewLayer;
            cue.transform.SetParent(stage, false);
            cue.useWorldSpace = false;
            cue.loop = true;
            cue.widthMultiplier = .013f;
            cue.positionCount = 48;
            cue.sharedMaterial = cueMaterial;
            for (int i = 0; i < cue.positionCount; i++)
            {
                float angle = i * 2 * Mathf.PI / cue.positionCount;
                cue.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius);
            }
            return cue;
        }

        public void SetVisible(bool visible)
        {
            panel.gameObject.SetActive(visible);
            stage.gameObject.SetActive(visible);
            if (visible)
            {
                nextRender = Time.unscaledTime;
                lastRender = nextRender - RenderInterval;
            }
        }

        public void Calibrate(Vector3 viewPosition, Quaternion viewYaw, Vector3? mirrorViewOffset = null)
        {
            anchor = viewPosition;
            inverseAnchorYaw = Quaternion.Inverse(viewYaw);
            Vector3 position = anchor + viewYaw * (mirrorViewOffset ?? new Vector3(-.12f, -.35f, 2.05f));
            panel.transform.SetPositionAndRotation(position,
                Quaternion.LookRotation(Vector3.ProjectOnPlane(position - anchor, Vector3.up), Vector3.up));
            label.text = SessionLanguage.Text("Teaching mirror", "教学镜");
            heightCalibrated = false; cameraBlend = 0;
            cameraLeftKnee = cameraRightKnee = Vector3.forward;
            cameraLeftYaw = cameraRightYaw = cameraLeftPitch = cameraRightPitch = 0f;
            StanceMatched = false;
            holdTime = HeadDrop = stanceBlend = baselineHeight = 0;
            TargetHeadDrop = 0;
            headSample.Reset(Vector3.zero);
            leftSample.Reset(new Vector3(-.29f, rig.EyeHeight - .52f, .24f));
            rightSample.Reset(new Vector3(.29f, rig.EyeHeight - .52f, .24f));
            rig.Reset();
            nextRender = Time.unscaledTime;
            lastRender = nextRender - RenderInterval;
        }

        public void UpdateLabel() => label.text = SessionLanguage.Text("Teaching mirror", "教学镜");

        public void Update(TaiChiRoutine.Frame frame, Transform headset, bool headTracked,
            Transform leftHand, bool leftTracked, Transform rightHand, bool rightTracked,
            Transform leftTarget, Color leftColor, Transform rightTarget, Color rightColor, bool showTargets, TaiChiFootwork feet = null)
        {
            if (!panel.gameObject.activeSelf) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            Vector3 rawHead = ToView(headset.position);
            headSample.Step(headTracked, rawHead, inverseAnchorYaw * headset.rotation, dt);
            leftSample.Step(leftTracked, PreviewPoint(leftHand.position), Quaternion.identity, dt, rig.RelaxedWrist(false));
            rightSample.Step(rightTracked, PreviewPoint(rightHand.position), Quaternion.identity, dt, rig.RelaxedWrist(true));
            if (headSample.Ready && !heightCalibrated)
            {
                baselineHeight = rawHead.y;
                heightCalibrated = true;
            }
            if (HeadTrackingReady) HeadDrop = baselineHeight - headSample.Position.y;

            // Height unlocks an inferred version of the current demonstration stance, never lesson progress.
            TargetHeadDrop = Mathf.Clamp(frame.drop, 0, .12f);
            float tolerance = StanceMatched ? .046f : .032f;
            bool close = showTargets && HeadTrackingReady && Mathf.Abs(HeadDrop - TargetHeadDrop) <= tolerance;
            holdTime = close ? holdTime + dt : 0;
            StanceMatched = close && (StanceMatched || holdTime >= StanceHoldSeconds);
            stanceBlend = Mathf.Lerp(stanceBlend, StanceMatched ? 1 : 0, 1 - Mathf.Exp(-dt * 7));

            float now = Time.unscaledTime;
            if (now < nextRender) return;
            nextRender = Mathf.Max(now, nextRender + RenderInterval);
            float renderStep = Mathf.Clamp(now - lastRender, .001f, .065f);
            lastRender = now;
            Vector3 headOffset = headSample.Position;
            headOffset.y = -HeadDrop;
            bool measured = feet != null && feet.IsTracked(Time.realtimeSinceStartupAsDouble);
            if (measured)
            {
                cameraLeft = feet.LeftFootOffset;
                cameraRight = feet.RightFootOffset;
                cameraLeftKnee = feet.LeftKneeHint;
                cameraRightKnee = feet.RightKneeHint;
                cameraLeftYaw = feet.LeftFootYaw;
                cameraRightYaw = feet.RightFootYaw;
                cameraLeftPitch = feet.LeftFootPitch;
                cameraRightPitch = feet.RightFootPitch;
            }
            cameraBlend = Mathf.MoveTowards(cameraBlend, measured ? 1f : 0f, renderStep * 5f);
            rig.Apply(frame, headOffset, headSample.Rotation, leftSample.Position, rightSample.Position,
                feet == null ? stanceBlend : 0f, renderStep, cameraLeft, cameraRight, cameraBlend,
                cameraLeftKnee, cameraRightKnee, cameraLeftYaw, cameraRightYaw, cameraLeftPitch, cameraRightPitch);
            var center = rig.PreviewCenter;
            camera.transform.localPosition = new Vector3(center.x * .62f, 1f, 3f);
            camera.orthographicSize = 1.03f + Mathf.Abs(center.x) * .14f;
            SyncCue(leftCue, leftTarget, leftColor, showTargets);
            SyncCue(rightCue, rightTarget, rightColor, showTargets);
            camera.Render();
        }

        Vector3 ToView(Vector3 point) => inverseAnchorYaw * (point - anchor);
        Vector3 PreviewPoint(Vector3 point) => ToView(point) + Vector3.up * rig.EyeHeight;

        void SyncCue(LineRenderer cue, Transform target, Color color, bool visible)
        {
            cue.enabled = visible;
            if (!visible) return;
            cue.transform.localPosition = PreviewPoint(target.position);
            color.a = .92f;
            cue.startColor = cue.endColor = color;
        }

        public void Dispose()
        {
            if (camera) camera.targetTexture = null;
            texture.Release();
            Object.Destroy(texture);
            Object.Destroy(cueMaterial);
            if (stage) Object.Destroy(stage.gameObject);
            if (panel) Object.Destroy(panel.gameObject);
        }
    }
}
