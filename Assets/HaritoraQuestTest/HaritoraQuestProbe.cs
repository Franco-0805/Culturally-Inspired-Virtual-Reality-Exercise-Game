using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace HaritoraQuestTest
{
    public sealed class HaritoraQuestProbe : MonoBehaviour
    {
        public const int Port = 9000;
        private const float LiveSeconds = 0.75f;
        private static readonly string[] RoleNames = { "Left foot", "Right foot", "Left knee", "Right knee" };

        private sealed class Pose
        {
            public Vector3 Position;
            public Vector3 Rotation;
            public float PositionAt = float.NegativeInfinity;
            public float RotationAt = float.NegativeInfinity;
        }

        private readonly Pose[] poses = new Pose[9];
        private readonly int[] roles = new int[4];
        private readonly int[] sortedIds = new int[8];
        private readonly byte[] buffer = new byte[65536];
        private readonly StringBuilder text = new StringBuilder(850);
        private Socket receiver;
        private Action<int, bool, float, float, float> receivePose;
        private Text status;
        private Text roleDisplay;
        private Text rawDisplay;
        private Transform panel;
        private string socketError;
        private string mapMessage = "Face forward, stand with feet apart, then press A.";
        private float now;
        private float nextRefresh;
        private bool wasA;
        private bool wasB;
        private int datagrams;
        private int decoded;
        private int selectedRole = -1;
        private float lastPacket = float.NegativeInfinity;
        private float lastPose = float.NegativeInfinity;

        private void Awake()
        {
            for (int id = 1; id < poses.Length; id++)
                poses[id] = new Pose();

            receivePose = UpdatePose;
            Application.runInBackground = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            MakePanel();
        }

        private void OnEnable()
        {
            OpenReceiver();
            Application.onBeforeRender += UpdateHeadPose;
        }

        private void OnDisable()
        {
            Application.onBeforeRender -= UpdateHeadPose;
            receiver?.Dispose();
            receiver = null;
        }

        private void OpenReceiver()
        {
            receiver?.Dispose();
            receiver = null;
            try
            {
                var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                try
                {
                    socket.Bind(new IPEndPoint(IPAddress.Loopback, Port));
                    socket.Blocking = false;
                    receiver = socket;
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
                socketError = null;
            }
            catch (SocketException exception)
            {
                socketError = $"{exception.SocketErrorCode}. Close VRChat or another OSC listener. Press B to retry.";
                Debug.LogError($"Haritora test UDP {Port}: {exception}");
            }
        }

        private void Update()
        {
            now = Time.unscaledTime;
            UpdateHeadPose();
            ReceivePackets();
            ReadControls();
            if (now < nextRefresh)
                return;

            nextRefresh = now + 0.1f;
            RefreshPanel();
        }

        private void UpdateHeadPose()
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (head.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position))
                transform.localPosition = position;
            if (head.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
                transform.localRotation = rotation;
        }

        private void ReceivePackets()
        {
            if (receiver == null)
                return;

            for (int index = 0; index < 256; index++)
            {
                try
                {
                    if (!receiver.Poll(0, SelectMode.SelectRead))
                        return;

                    int length = receiver.Receive(buffer);
                    datagrams++;
                    lastPacket = now;
                    decoded += HaritoraOsc.Read(buffer, length, receivePose);
                }
                catch (SocketException exception)
                {
                    if (exception.SocketErrorCode == SocketError.WouldBlock)
                        return;
                    socketError = $"{exception.SocketErrorCode}. Press B to retry.";
                    receiver.Dispose();
                    receiver = null;
                    return;
                }
            }
        }

        private void UpdatePose(int id, bool rotation, float x, float y, float z)
        {
            lastPose = now;
            Pose pose = poses[id];
            var value = new Vector3(x, y, z);
            if (rotation)
            {
                pose.Rotation = value;
                pose.RotationAt = now;
            }
            else
            {
                pose.Position = value;
                pose.PositionAt = now;
            }
        }

        private void ReadControls()
        {
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            right.TryGetFeatureValue(CommonUsages.primaryButton, out bool a);
            right.TryGetFeatureValue(CommonUsages.secondaryButton, out bool b);
#if UNITY_EDITOR
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            a |= keyboard != null && keyboard.aKey.isPressed;
            b |= keyboard != null && keyboard.bKey.isPressed;
#endif
            if (a && !wasA)
            {
                if (selectedRole < 0)
                    SuggestRoles();
                else
                    CycleRoleId();
            }
            if (b && !wasB)
            {
                if (receiver == null)
                    OpenReceiver();
                else
                    selectedRole = selectedRole == roles.Length - 1 ? -1 : selectedRole + 1;
            }
            wasA = a;
            wasB = b;
        }

        private bool PositionLive(int id) => id > 0 && now - poses[id].PositionAt <= LiveSeconds;

        private void SuggestRoles()
        {
            Array.Clear(roles, 0, roles.Length);
            int count = 0;
            for (int id = 1; id < poses.Length; id++)
            {
                if (!PositionLive(id))
                    continue;
                int index = count++;
                while (index > 0 && poses[sortedIds[index - 1]].Position.y > poses[id].Position.y)
                {
                    sortedIds[index] = sortedIds[index - 1];
                    index--;
                }
                sortedIds[index] = id;
            }

            if (count < 2 || !AssignPair(0, sortedIds[0], sortedIds[1], 0.18f))
            {
                mapMessage = "Couldn't suggest feet. Stand with feet apart or use B and A to choose IDs.";
                return;
            }

            float feetHeight = (poses[roles[0]].Position.y + poses[roles[1]].Position.y) * 0.5f;
            if (count >= 4 && poses[sortedIds[2]].Position.y - feetHeight >= 0.18f
                && poses[sortedIds[3]].Position.y - feetHeight <= 0.65f)
                AssignPair(2, sortedIds[2], sortedIds[3], 0.20f);

            mapMessage = "Suggested IDs. Lift each foot, then bend each knee to check labels.";
        }

        private bool AssignPair(int role, int first, int second, float maxHeightDifference)
        {
            Vector3 p = poses[first].Position;
            Vector3 q = poses[second].Position;
            if (Mathf.Abs(p.y - q.y) > maxHeightDifference || Mathf.Abs(p.x - q.x) < 0.06f)
                return false;

            roles[role] = p.x < q.x ? first : second;
            roles[role + 1] = p.x < q.x ? second : first;
            return true;
        }

        private void CycleRoleId()
        {
            int previous = roles[selectedRole];
            for (int step = 1; step <= poses.Length; step++)
            {
                int candidate = (previous + step) % poses.Length;
                if (candidate != 0 && !PositionLive(candidate))
                    continue;

                if (candidate != 0)
                {
                    // A number can belong to only one role. Keep both assignments when swapping.
                    int other = Array.IndexOf(roles, candidate);
                    if (other >= 0 && other != selectedRole)
                        roles[other] = previous;
                }
                roles[selectedRole] = candidate;
                mapMessage = "Manual IDs. Check one limb at a time against the live values.";
                return;
            }
        }

        private void RefreshPanel()
        {
            bool receiving = now - lastPose <= LiveSeconds;
            string message = receiving ? "Live tracker poses"
                : now - lastPacket <= LiveSeconds ? "OSC arriving, awaiting numbered poses"
                : "Waiting for Shiftall VR Manager";
            status.color = socketError != null ? new Color32(255, 156, 135, 255)
                : receiving ? new Color32(125, 229, 196, 255)
                : new Color32(255, 217, 145, 255);
            status.text = socketError ?? message
                + $"   |   127.0.0.1:{Port}   |   {datagrams} packets / {decoded} pose messages";

            text.Clear();
            for (int role = 0; role < roles.Length; role++)
            {
                text.Append(selectedRole == role ? "> " : "  ").Append(RoleNames[role]).Append("   ");
                int id = roles[role];
                if (id == 0)
                    text.AppendLine("ID not assigned");
                else
                    AppendPose(id);
            }
            text.AppendLine().Append(mapMessage);
            roleDisplay.text = text.ToString();

            text.Clear();
            for (int id = 1; id < poses.Length; id++)
            {
                if (float.IsNegativeInfinity(poses[id].PositionAt) && float.IsNegativeInfinity(poses[id].RotationAt))
                    continue;
                AppendPose(id);
            }
            rawDisplay.text = text.Length > 0 ? text.ToString() : "No numbered pose messages yet.";
        }

        private void AppendPose(int id)
        {
            Pose pose = poses[id];
            text.Append('#').Append(id);
            if (PositionLive(id))
                text.Append("   X ").Append(pose.Position.x.ToString("F2")).Append("   Y ")
                    .Append(pose.Position.y.ToString("F2")).Append("   Z ").Append(pose.Position.z.ToString("F2"));
            else
                text.Append("   position unavailable");
            if (now - pose.RotationAt <= LiveSeconds)
                text.Append("   |   rot ").Append(pose.Rotation.x.ToString("F0")).Append("/")
                    .Append(pose.Rotation.y.ToString("F0")).Append("/").Append(pose.Rotation.z.ToString("F0")).Append(" deg");
            text.AppendLine();
        }

        private void MakePanel()
        {
            var canvasObject = new GameObject("Haritora live diagnostics", typeof(RectTransform), typeof(Canvas));
            panel = canvasObject.transform;
            panel.SetParent(transform, false);
            panel.localPosition = new Vector3(0, 0, 1.55f);
            panel.localScale = Vector3.one * 0.00155f;
            var page = (RectTransform)panel;
            page.sizeDelta = new Vector2(1040, 680);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = GetComponent<Camera>();

            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            var backgroundRect = (RectTransform)background.transform;
            backgroundRect.SetParent(panel, false);
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = backgroundRect.offsetMax = Vector2.zero;
            background.GetComponent<Image>().color = new Color32(14, 23, 36, 255);

            Label("HARITORAX 2  /  QUEST 3S", 28, 28, 36, new Color32(231, 240, 249, 255));
            status = Label("", 76, 25, 52, Color.white);
            Label("Left and right limb check", 143, 27, 36, new Color32(231, 240, 249, 255));
            roleDisplay = Label("", 184, 22, 155, new Color32(193, 213, 231, 255));
            Label("Raw tracker IDs  /  position in metres", 351, 25, 36, new Color32(231, 240, 249, 255));
            rawDisplay = Label("", 391, 21, 211, new Color32(193, 213, 231, 255));
            Label("A: suggest IDs   ·   B: select a limb, then A: change its ID", 625, 23, 32,
                new Color32(150, 179, 206, 255));
        }

        private Text Label(string content, float top, int size, float height, Color color)
        {
            var item = new GameObject("Label", typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)item.transform;
            rect.SetParent(panel, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(32, -top);
            rect.sizeDelta = new Vector2(976, height);
            var label = item.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.color = color;
            label.text = content;
            label.raycastTarget = false;
            return label;
        }
    }
}
