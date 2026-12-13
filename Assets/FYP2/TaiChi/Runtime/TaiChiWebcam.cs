using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace FYP2.TaiChi
{
    public interface ITaiChiPoseSource : IDisposable
    {
        string Failure { get; }
        string ModelId { get; }
        bool TryGetPreview(out Texture texture, out int clockwiseRotation, out bool verticallyMirrored);
        TaiChiCameraPose Poll(double now);
    }

    // WebCamTexture is read only on Unity's thread (preferring AsyncGPUReadback via a reusable
    // RenderTexture with automatic fallback to GetPixels32). A single worker owns the native
    // MediaPipe detector and its RGB buffer; if it is busy, intermediate frames are dropped.
    public sealed class TaiChiWebcam : ITaiChiPoseSource
    {
        const double TargetFrameInterval = 1.0 / 20.0;
        readonly object gate = new object();
        readonly string model;
        readonly WebCamTexture source;
        RenderTexture readbackRT;
        Color32[] pixels;
        bool stopped, busy, pending, readbackPending;
        bool useAsyncReadback;
        int width, height, rotation;
        bool flipped;
        double captureTime, nextRead, openedAt;
        TaiChiCameraPose result;
        string failure;

        public string Failure { get { lock (gate) return failure; } }
        public string ModelId { get; }
        public string DeviceName { get; }

        public static string ResolveModelPath(out string modelId)
        {
            string dir = Path.Combine(Application.streamingAssetsPath, "TaiChiPose");
            string full = Path.Combine(dir, "pose_landmarker_full.task");
            if (File.Exists(full))
            {
                modelId = "mediapipe_pose_full_v2";
                return full;
            }
            modelId = "mediapipe_pose_lite_v2";
            return Path.Combine(dir, "pose_landmarker_lite.task");
        }

        public static string[] AvailableDevices()
        {
            var devices = WebCamTexture.devices;
            if (devices == null || devices.Length == 0) return Array.Empty<string>();
            var list = new List<string>(devices.Length);
            string preferred = DefaultDevice();
            if (!string.IsNullOrEmpty(preferred)) list.Add(preferred);
            foreach (var dev in devices)
            {
                if (!string.IsNullOrEmpty(dev.name) && !list.Contains(dev.name))
                    list.Add(dev.name);
            }
            return list.ToArray();
        }

        public static string DefaultDevice()
        {
            var devices = WebCamTexture.devices;
            foreach (var dev in devices)
                if (dev.isFrontFacing || dev.name.IndexOf("integrated", StringComparison.OrdinalIgnoreCase) >= 0) return dev.name;
            return devices.Length > 0 ? devices[0].name : null;
        }

        public TaiChiWebcam(string device)
        {
            if (string.IsNullOrEmpty(device)) throw new InvalidOperationException("No webcam is available.");
            DeviceName = device;
            model = ResolveModelPath(out string resolvedId);
            ModelId = resolvedId;
            useAsyncReadback = SystemInfo.supportsAsyncGPUReadback;
            openedAt = Time.realtimeSinceStartupAsDouble;
            source = new WebCamTexture(device, 640, 480, 30);
            try
            {
                source.Play();
                new Thread(Work) { IsBackground = true, Name = "Tai Chi pose tracking" }.Start();
            }
            catch { Dispose(); throw; }
        }

        // Only the fitting screen asks for the live camera texture, on Unity's main thread.
        public bool TryGetPreview(out Texture texture, out int clockwiseRotation, out bool verticallyMirrored)
        {
            texture = null;
            clockwiseRotation = 0;
            verticallyMirrored = false;
            if (stopped || !source || !source.isPlaying || source.width <= 16 || source.height <= 16) return false;
            texture = source;
            clockwiseRotation = source.videoRotationAngle;
            verticallyMirrored = source.videoVerticallyMirrored;
            return true;
        }

        // The result carries the time of exposure/readout, not its arrival from inference.
        public TaiChiCameraPose Poll(double now)
        {
            TaiChiCameraPose last;
            bool shouldRead = false;
            lock (gate)
            {
                if (stopped || failure != null) return null;
                last = result;
                result = null;
                if (!busy && !readbackPending && now >= nextRead && source.didUpdateThisFrame && source.width > 16)
                {
                    shouldRead = true;
                    nextRead = now + TargetFrameInterval;
                }
                if (now - Math.Max(openedAt, captureTime) > 8 && !busy && !readbackPending)
                    failure = "The camera stopped supplying frames. Check Windows camera access and close other camera apps.";
            }

            if (shouldRead)
                CaptureFrame(now);

            return last;
        }

        void CaptureFrame(double now)
        {
            int w = source.width, h = source.height;
            int rot = source.videoRotationAngle;
            bool mirrorY = source.videoVerticallyMirrored;

            if (useAsyncReadback)
            {
                if (!readbackRT || readbackRT.width != w || readbackRT.height != h)
                {
                    if (readbackRT) readbackRT.Release();
                    readbackRT = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                    {
                        name = "Tai Chi webcam readback"
                    };
                    readbackRT.Create();
                }

                // Graphics.Blit into a RenderTexture on D3D11/top-origin APIs keeps bottom-up
                // row order on AsyncGPUReadback when we flip only if the backend does not invert it.
                Graphics.Blit(source, readbackRT);
                readbackPending = true;
                AsyncGPUReadback.Request(readbackRT, 0, TextureFormat.RGBA32, request =>
                    OnReadbackComplete(request, w, h, rot, mirrorY ^ AsyncReadbackNeedsVerticalFlip, now));
                return;
            }

            DispatchSyncPixels(w, h, rot, mirrorY, now);
        }

        // Verified against D3D11 RenderTexture readback in TaiChiWebcamVerification.
        public static bool AsyncReadbackNeedsVerticalFlip => false;

        void OnReadbackComplete(AsyncGPUReadbackRequest request, int w, int h, int rot, bool mirrorY, double capturedAt)
        {
            readbackPending = false;
            if (stopped) return;
            if (request.hasError)
            {
                useAsyncReadback = false;
                if (source && source.isPlaying && source.width > 16)
                    DispatchSyncPixels(source.width, source.height, source.videoRotationAngle, source.videoVerticallyMirrored, capturedAt);
                return;
            }

            NativeArray<Color32> raw = request.GetData<Color32>();
            if (raw.Length != w * h) return;
            lock (gate)
            {
                if (stopped || busy) return;
                if (pixels == null || pixels.Length != raw.Length) pixels = new Color32[raw.Length];
                raw.CopyTo(pixels);
                width = w; height = h; rotation = rot; flipped = mirrorY;
                captureTime = capturedAt;
                busy = pending = true;
                Monitor.Pulse(gate);
            }
        }

        void DispatchSyncPixels(int w, int h, int rot, bool mirrorY, double capturedAt)
        {
            lock (gate)
            {
                if (stopped || busy) return;
                width = w; height = h;
                if (pixels == null || pixels.Length != w * h) pixels = new Color32[w * h];
                pixels = source.GetPixels32(pixels);
                rotation = rot; flipped = mirrorY;
                captureTime = capturedAt;
                busy = pending = true;
                Monitor.Pulse(gate);
            }
        }

        void Work()
        {
            try
            {
                using (var detector = new TaiChiPoseDetector(model))
                {
                    byte[] rgb = null;
                    while (true)
                    {
                        int w, h, rot;
                        bool mirrorY;
                        double ts;
                        lock (gate)
                        {
                            while (!stopped && !pending) Monitor.Wait(gate);
                            if (stopped) return;
                            pending = false;
                            w = width; h = height; rot = rotation; mirrorY = flipped; ts = captureTime;
                        }
                        bool quarter = rot == 90 || rot == 270;
                        int outWidth = quarter ? h : w, outHeight = quarter ? w : h;
                        int required = w * h * 3;
                        if (rgb == null || rgb.Length != required) rgb = new byte[required];
                        ToUprightRgb(pixels, w, h, rot, mirrorY, rgb);
                        var sample = detector.Detect(rgb, outWidth, outHeight, ts);
                        lock (gate) { result = sample; busy = false; }
                    }
                }
            }
            catch (Exception ex) { lock (gate) { failure = ex.Message; busy = false; } }
        }

        public static void ToUprightRgb(Color32[] source, int width, int height, int rotation, bool verticallyMirrored, byte[] rgb)
        {
            if (rotation == 0)
            {
                for (int y = 0; y < height; y++)
                {
                    int srcRow = (verticallyMirrored ? y : height - 1 - y) * width;
                    int dstOffset = y * width * 3;
                    for (int x = 0; x < width; x++)
                    {
                        var c = source[srcRow + x];
                        rgb[dstOffset] = c.r;
                        rgb[dstOffset + 1] = c.g;
                        rgb[dstOffset + 2] = c.b;
                        dstOffset += 3;
                    }
                }
                return;
            }

            for (int y = 0; y < height; y++)
            {
                int row = (verticallyMirrored ? y : height - 1 - y) * width;
                for (int x = 0; x < width; x++)
                {
                    int target;
                    switch (rotation)
                    {
                        case 90: target = x * height + height - 1 - y; break;
                        case 180: target = (height - 1 - y) * width + width - 1 - x; break;
                        case 270: target = (width - 1 - x) * height + y; break;
                        default: target = y * width + x; break;
                    }
                    var c = source[row + x];
                    int i = target * 3; rgb[i] = c.r; rgb[i + 1] = c.g; rgb[i + 2] = c.b;
                }
            }
        }

        public void Dispose()
        {
            lock (gate) { if (stopped) return; stopped = true; Monitor.Pulse(gate); }
            if (readbackRT) { readbackRT.Release(); UnityEngine.Object.Destroy(readbackRT); readbackRT = null; }
            if (source) { if (source.isPlaying) source.Stop(); UnityEngine.Object.Destroy(source); }
        }
    }
}
