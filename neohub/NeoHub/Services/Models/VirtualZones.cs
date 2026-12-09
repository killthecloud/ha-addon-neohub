namespace NeoHub.Services.Models
{
    /// <summary>
    /// Panel conditions that are not zones, exposed to Home Assistant as extra
    /// zones so the existing integration creates a binary sensor for each.
    /// Numbers sit above the Neo's 128-zone range so they never clash with real zones.
    /// They are given no partitions, which keeps them off the partition cards on the Home page.
    /// </summary>
    public static class VirtualZones
    {
        public const byte TwoWireSmoke = 250;
        public const byte TwoWireSmokeTrouble = 251;
        public const byte NoEntryDelay = 252;

        private static readonly byte[] All = { TwoWireSmoke, TwoWireSmokeTrouble, NoEntryDelay };

        public static bool IsVirtual(byte zoneNumber) => Array.IndexOf(All, zoneNumber) >= 0;

        private static ZoneState Create(byte zoneNumber) => zoneNumber switch
        {
            TwoWireSmoke => new ZoneState
            {
                ZoneNumber = zoneNumber,
                DisplayNameLine1 = "2-Wire Smoke",
                VirtualDeviceClass = "smoke"
            },
            TwoWireSmokeTrouble => new ZoneState
            {
                ZoneNumber = zoneNumber,
                DisplayNameLine1 = "2-Wire Smoke Trouble",
                VirtualDeviceClass = "safety"
            },
            NoEntryDelay => new ZoneState
            {
                ZoneNumber = zoneNumber,
                DisplayNameLine1 = "No Entry Delay Armed",
                VirtualDeviceClass = ""
            },
            _ => throw new ArgumentOutOfRangeException(nameof(zoneNumber))
        };

        /// <summary>Adds any missing virtual zones (closed) so they appear in full_state.</summary>
        public static void EnsureAll(IPanelStateService service, string sessionId)
        {
            foreach (var zoneNumber in All)
            {
                if (service.GetZone(sessionId, zoneNumber) is null)
                    service.UpdateZone(sessionId, Create(zoneNumber));
            }
        }

        /// <summary>Sets a virtual zone open or closed, creating it if needed.</summary>
        public static void Set(IPanelStateService service, string sessionId, byte zoneNumber, bool open, DateTime at)
        {
            var zone = service.GetZone(sessionId, zoneNumber) ?? Create(zoneNumber);
            zone.IsOpen = open;
            zone.LastUpdated = at;
            service.UpdateZone(sessionId, zone);
        }
    }
}
