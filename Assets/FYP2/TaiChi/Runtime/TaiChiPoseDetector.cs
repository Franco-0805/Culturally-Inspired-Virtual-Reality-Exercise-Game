using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace FYP2.TaiChi
{
    // Both arrays use anatomical left/right. Image positions are in the upright, unmirrored image.
    public sealed class TaiChiCameraPose
    {
        public const int Count = 33;
        public readonly Vector3[] World = new Vector3[Count];
        public readonly Vector2[] Image = new Vector2[Count];
        public readonly float[] Confidence = new float[Count];
        public double CapturedAt;
        public float Aspect;
        public bool Detected;
    }

    // Synchronous MediaPipe Tasks C API (0.10.32). The capture worker owns this instance.
    public sealed class TaiChiPoseDetector : IDisposable
    {
        const string Library = "libmediapipe";
        [StructLayout(LayoutKind.Sequential)] struct BaseOptions
        {
            public IntPtr buffer;
            public uint size;
            public IntPtr path;
            public int acceleration;
        }
        [StructLayout(LayoutKind.Sequential)] struct Options
        {
            public BaseOptions model;
            public int mode, poses;
            public float detection, presence, tracking;
            public byte segmentation;
            public IntPtr callback;
        }
        [StructLayout(LayoutKind.Sequential)] struct ListView { public IntPtr data; public uint count; }
        [StructLayout(LayoutKind.Sequential)] struct Result { public ListView masks, normalized, world; }
        [StructLayout(LayoutKind.Sequential)] struct Landmark
        {
            public float x, y, z;
            public byte hasVisibility;
            public float visibility;
            public byte hasPresence;
            public float presence;
            public IntPtr name;
        }
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)]
        static extern int MpPoseLandmarkerCreate(ref Options options, out IntPtr detector, out IntPtr error);
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)]
        static extern int MpPoseLandmarkerDetectForVideo(IntPtr detector, IntPtr image, IntPtr processing, long milliseconds, out Result result, out IntPtr error);
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)]
        static extern void MpPoseLandmarkerCloseResult(ref Result result);
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)]
        static extern int MpPoseLandmarkerClose(IntPtr detector, out IntPtr error);
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)]
        static extern int MpImageCreateFromUint8Data(int format, int width, int height, [In] byte[] pixels, int size, out IntPtr image, out IntPtr error);
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)]
        static extern void MpImageFree(IntPtr image);
        [DllImport(Library, CallingConvention=CallingConvention.Cdecl)]
        static extern void MpErrorFree(IntPtr error);

        static readonly int Stride = Marshal.SizeOf(typeof(Landmark));
        IntPtr handle;
        GCHandle weights;
        long lastTimestamp = -1;
        public TaiChiPoseDetector(string modelPath)
        {
            byte[] bytes = File.ReadAllBytes(modelPath);
            weights = GCHandle.Alloc(bytes, GCHandleType.Pinned);
            try
            {
                var opts = new Options {
                    model = new BaseOptions { buffer = weights.AddrOfPinnedObject(), size = (uint)bytes.Length },
                    mode = 2, poses = 1, detection = .55f, presence = .55f, tracking = .55f
                };
                Check(MpPoseLandmarkerCreate(ref opts, out handle, out var error), error);
            }
            catch { weights.Free(); throw; }
        }

        public TaiChiCameraPose Detect(byte[] rgb, int width, int height, double capturedAt)
        {
            if (handle == IntPtr.Zero) throw new ObjectDisposedException(nameof(TaiChiPoseDetector));
            if (width <= 0 || height <= 0 || (long)width * height * 3 != rgb.Length)
                throw new ArgumentException("Expected an upright RGB frame.");
            var pose = new TaiChiCameraPose { CapturedAt = capturedAt, Aspect = (float)width / height };
            Check(MpImageCreateFromUint8Data(1, width, height, rgb, rgb.Length, out var image, out var error), error);
            try
            {
                long timestamp = Math.Max(lastTimestamp + 1, (long)(capturedAt * 1000));
                lastTimestamp = timestamp;
                Check(MpPoseLandmarkerDetectForVideo(handle, image, IntPtr.Zero, timestamp, out var result, out error), error);
                try
                {
                    if (result.normalized.count == 0 || result.world.count == 0) return pose;
                    var uv = Marshal.PtrToStructure<ListView>(result.normalized.data);
                    var world = Marshal.PtrToStructure<ListView>(result.world.data);
                    if (uv.count < TaiChiCameraPose.Count || world.count < TaiChiCameraPose.Count) return pose;
                    for (int i = 0; i < TaiChiCameraPose.Count; i++)
                    {
                        var a = Marshal.PtrToStructure<Landmark>(IntPtr.Add(uv.data, i * Stride));
                        var b = Marshal.PtrToStructure<Landmark>(IntPtr.Add(world.data, i * Stride));
                        pose.Image[i] = new Vector2(a.x, a.y);
                        pose.World[i] = new Vector3(b.x, b.y, b.z);
                        pose.Confidence[i] = Mathf.Min(a.hasVisibility != 0 ? a.visibility : 0, a.hasPresence != 0 ? a.presence : 1);
                    }
                    pose.Detected = true;
                    return pose;
                }
                finally { MpPoseLandmarkerCloseResult(ref result); }
            }
            finally { MpImageFree(image); }
        }

        static void Check(int status, IntPtr error)
        {
            if (error == IntPtr.Zero && status == 0) return;
            string msg = error != IntPtr.Zero ? Marshal.PtrToStringAnsi(error) : "MediaPipe status " + status;
            if (error != IntPtr.Zero) MpErrorFree(error);
            if (status != 0) throw new InvalidOperationException(msg);
        }

        public void Dispose()
        {
            try
            {
                if (handle != IntPtr.Zero)
                {
                    var detector = handle; handle = IntPtr.Zero;
                    Check(MpPoseLandmarkerClose(detector, out var error), error);
                }
            }
            finally { if (weights.IsAllocated) weights.Free(); }
        }
    }
}
