namespace NeoHub.Services.Models
{
    /// <summary>
    /// State of a single zone (belongs to session, associated with partitions).
    /// </summary>
    public class ZoneState
    {
        public byte ZoneNumber { get; set; }
        public string? DisplayNameLine1 { get; set; }
        public string? DisplayNameLine2 { get; set; }
        public string DisplayName =>
            (DisplayNameLine1, DisplayNameLine2) switch
            {
                (not null, not null) => $"{DisplayNameLine1} {DisplayNameLine2}",
                (not null, null) => DisplayNameLine1,
                _ => $"Zone {ZoneNumber}"
            };
        public bool IsOpen { get; set; }
        public bool IsFaulted { get; set; }
        public bool IsTampered { get; set; }
        public bool IsBypassed { get; set; }
        public List<byte> Partitions { get; set; } = new(); // Which partitions this zone is associated with

        /// <summary>
        /// Zone type from the installer configuration, when it has been read.
        /// </summary>
        public NeoHub.Services.PanelConfiguration.Sections.ZoneDefinition? Definition { get; set; }

        /// <summary>
        /// Set only on virtual zones (see <see cref="VirtualZones"/>): the Home Assistant
        /// device class to report for this sensor.
        /// </summary>
        public string? VirtualDeviceClass { get; set; }
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    }
}