using DSC.TLink.ITv2.Enumerations;
using DSC.TLink.Serialization;

namespace DSC.TLink.ITv2.Messages
{
    // These three messages have no published layout. Each one keeps its whole
    // payload in Data (so it can never fail to deserialize) and decodes the
    // fields that were confirmed from a live capture on a PowerSeries Neo
    // (2026-12-08). Fields are mostly "compact integers": a length byte
    // followed by that many value bytes, e.g. [01 01] = 1, [02 00 F0] = 240.

    /// <summary>
    /// 0x023B: a partition's siren turned on or off.
    /// Observed: on  = [01 01][01][02][02 00 F0]  (partition 1, active, type 2, 240 s cutoff)
    ///           off = [01 01][00][00][02 00 00]
    /// </summary>
    [ITv2Command(ITv2Command.Notification_Partition_Audible_Bell)]
    public record NotificationPartitionAudibleBell : IMessageData
    {
        public byte[] Data { get; init; } = Array.Empty<byte>();

        [IgnoreProperty]
        public int? Partition => RawPayload.ReadCompact(Data, 0, out _);

        [IgnoreProperty]
        public bool? BellActive => RawPayload.ByteAfterCompacts(Data, 1) is byte b ? b != 0 : null;
    }

    /// <summary>
    /// 0x0841: an alarm that does not belong to a zone (e.g. the PGM2 2-wire smoke input).
    /// Observed: [01 00][03][01] = alarm type 3 active, [01 00][03][00] = restored.
    /// </summary>
    [ITv2Command(ITv2Command.ModuleStatus_Miscellaneous_NonZone_Alarm_Status)]
    public record NotificationNonZoneAlarmStatus : IMessageData
    {
        public const byte TwoWireSmokeAlarmType = 0x03;

        public byte[] Data { get; init; } = Array.Empty<byte>();

        [IgnoreProperty]
        public byte? AlarmType => RawPayload.ByteAfterCompacts(Data, 1);

        [IgnoreProperty]
        public bool? Active => Data.Length >= 4 ? Data[^1] != 0 : null;
    }

    /// <summary>
    /// 0x0823: a trouble condition started or cleared.
    /// Observed for the PGM2 2-wire smoke loop:
    ///   [01 00][01 94][01 00][01] = trouble present, last byte 00 = restored.
    /// </summary>
    [ITv2Command(ITv2Command.ModuleStatus_Trouble_Detail_Notification)]
    public record NotificationTroubleDetail : IMessageData
    {
        private static readonly byte[] TwoWireSmokeTroublePrefix = { 0x01, 0x00, 0x01, 0x94, 0x01, 0x00 };

        public byte[] Data { get; init; } = Array.Empty<byte>();

        [IgnoreProperty]
        public bool IsTwoWireSmokeTrouble =>
            Data.Length == TwoWireSmokeTroublePrefix.Length + 1
            && Data.AsSpan(0, TwoWireSmokeTroublePrefix.Length).SequenceEqual(TwoWireSmokeTroublePrefix);

        [IgnoreProperty]
        public bool? Active => Data.Length > 0 ? Data[^1] != 0 : null;
    }

    internal static class RawPayload
    {
        /// <summary>Reads a compact integer at offset; returns null if the data is too short.</summary>
        internal static int? ReadCompact(byte[] data, int offset, out int next)
        {
            next = offset;
            if (offset >= data.Length) return null;
            int length = data[offset];
            if (length < 1 || length > 4 || offset + 1 + length > data.Length) return null;

            int value = 0;
            for (int i = 0; i < length; i++)
                value = (value << 8) | data[offset + 1 + i];

            next = offset + 1 + length;
            return value;
        }

        /// <summary>Skips <paramref name="compactCount"/> compact integers and returns the next plain byte.</summary>
        internal static byte? ByteAfterCompacts(byte[] data, int compactCount)
        {
            int offset = 0;
            for (int i = 0; i < compactCount; i++)
            {
                if (ReadCompact(data, offset, out offset) is null) return null;
            }
            return offset < data.Length ? data[offset] : null;
        }
    }
}
