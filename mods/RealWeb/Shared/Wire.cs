using System;
using System.IO;
using System.Text;

namespace PacketFord.RealWeb
{
    // Protocol 2: one-byte kind, little-endian int32 length, payload. Only raw JPEG frames
    // cross stdout; control commands on stdin remain newline-delimited UTF-8.
    internal static class Wire
    {
        internal const byte Text = 1, Frame = 2;
        private const int MaxPayload = 8 * 1024 * 1024;
        internal static void Write(BinaryWriter writer, byte kind, byte[] payload)
        {
            if (payload.Length > MaxPayload) throw new InvalidDataException("RealWeb packet too large");
            writer.Write(kind); writer.Write(payload.Length); writer.Write(payload); writer.Flush();
        }
        internal static bool Read(BinaryReader reader, out byte kind, out byte[] payload)
        {
            kind = 0; payload = Array.Empty<byte>();
            try { kind = reader.ReadByte(); } catch (EndOfStreamException) { return false; }
            int n = reader.ReadInt32();
            if ((kind != Text && kind != Frame) || n < 0 || n > MaxPayload)
                throw new InvalidDataException("Invalid RealWeb protocol packet; update both plugin and helper.");
            payload = reader.ReadBytes(n);
            if (payload.Length != n) throw new EndOfStreamException("Incomplete RealWeb packet");
            return true;
        }
    }
}
