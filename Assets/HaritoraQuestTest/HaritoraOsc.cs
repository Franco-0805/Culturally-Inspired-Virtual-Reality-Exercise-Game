using System;
using System.Text;

namespace HaritoraQuestTest
{
    public static class HaritoraOsc
    {
        private const string TrackerPrefix = "/tracking/trackers/";

        public static int Read(byte[] packet, int length, Action<int, bool, float, float, float> onPose)
        {
            return ReadElement(packet, 0, length, 0, onPose);
        }

        private static int ReadElement(byte[] packet, int start, int end, int depth,
            Action<int, bool, float, float, float> onPose)
        {
            int cursor = start;
            if (!ReadString(packet, ref cursor, end, out string address))
                return 0;

            if (address == "#bundle")
            {
                if (depth >= 4 || end - cursor < 8)
                    return 0;

                cursor += 8; // OSC bundle timetag
                int count = 0;
                while (end - cursor >= 4)
                {
                    int size = ReadInt(packet, cursor);
                    cursor += 4;
                    if (size <= 0 || (size & 3) != 0 || size > end - cursor)
                        break;

                    count += ReadElement(packet, cursor, cursor + size, depth + 1, onPose);
                    cursor += size;
                }
                return count;
            }

            if (!address.StartsWith(TrackerPrefix, StringComparison.Ordinal)
                || address.Length <= TrackerPrefix.Length + 1
                || address[TrackerPrefix.Length + 1] != '/')
                return 0;

            int id = address[TrackerPrefix.Length] - '0';
            bool rotation = address.EndsWith("/rotation", StringComparison.Ordinal);
            string expected = TrackerPrefix + id + (rotation ? "/rotation" : "/position");
            if (id < 1 || id > 8 || address != expected
                || !ReadString(packet, ref cursor, end, out string types)
                || types != ",fff" || end - cursor != 12)
                return 0;

            float x = BitConverter.Int32BitsToSingle(ReadInt(packet, cursor));
            float y = BitConverter.Int32BitsToSingle(ReadInt(packet, cursor + 4));
            float z = BitConverter.Int32BitsToSingle(ReadInt(packet, cursor + 8));
            if (!IsFinite(x) || !IsFinite(y) || !IsFinite(z))
                return 0;

            onPose(id, rotation, x, y, z);
            return 1;
        }

        private static bool ReadString(byte[] packet, ref int cursor, int end, out string value)
        {
            value = null;
            int start = cursor;
            while (cursor < end && packet[cursor] != 0)
                cursor++;

            if (cursor == end)
                return false;

            value = Encoding.ASCII.GetString(packet, start, cursor - start);
            cursor = start + ((cursor - start + 4) & ~3);
            return cursor <= end;
        }

        private static int ReadInt(byte[] packet, int index)
        {
            return packet[index] << 24 | packet[index + 1] << 16
                | packet[index + 2] << 8 | packet[index + 3];
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
