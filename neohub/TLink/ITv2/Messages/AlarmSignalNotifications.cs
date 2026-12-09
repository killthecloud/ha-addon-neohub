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
    /// Observed panel-level troubles all share one layout:
    ///   [01 00][01 code][01 00][state]   state 01 = present, 00 = restored
    /// with these codes (Neo, 2026-12-08):
    ///   0x09 AC power fail, 0x87 panel battery (missing), 0x94 PGM2 2-wire smoke loop.
    /// </summary>
    [ITv2Command(ITv2Command.ModuleStatus_Trouble_Detail_Notification)]
    public record NotificationTroubleDetail : IMessageData
    {
        public const byte AcPowerFailCode = 0x09;
        public const byte PanelBatteryCode = 0x87;
        public const byte TwoWireSmokeLoopCode = 0x94;

        public byte[] Data { get; init; } = Array.Empty<byte>();

        /// <summary>
        /// The trouble code for a panel-level trouble in the observed layout, otherwise null
        /// (other layouts, e.g. per-zone troubles, are not decoded yet).
        /// </summary>
        [IgnoreProperty]
        public byte? PanelTroubleCode =>
            Data.Length == 7
            && Data[0] == 0x01 && Data[1] == 0x00
            && Data[2] == 0x01
            && Data[4] == 0x01 && Data[5] == 0x00
                ? Data[3]
                : null;

        [IgnoreProperty]
        public bool IsTwoWireSmokeTrouble => PanelTroubleCode == TwoWireSmokeLoopCode;

        [IgnoreProperty]
        public bool? Active => Data.Length > 0 ? Data[^1] != 0 : null;
    }

    /// <summary>
    /// 0x023F: whether a partition has any trouble present.
    /// Layout [CompactInt partition][byte flags], non-zero flags = trouble present.
    /// Not yet seen from this panel; decoded so it can drive a catch-all trouble sensor if it arrives.
    /// </summary>
    [ITv2Command(ITv2Command.Notification_Partition_Trouble_Status)]
    public record NotificationPartitionTroubleStatus : IMessageData
    {
        public byte[] Data { get; init; } = Array.Empty<byte>();

        [IgnoreProperty]
        public int? Partition => RawPayload.ReadCompact(Data, 0, out _);

        [IgnoreProperty]
        public bool? TroublePresent => RawPayload.ByteAfterCompacts(Data, 1) is byte b ? b != 0 : null;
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
