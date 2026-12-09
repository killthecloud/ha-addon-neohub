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
        public const byte AcPowerTrouble = 253;
        public const byte PanelBatteryTrouble = 254;
        public const byte PanelTrouble = 255;

        private static readonly byte[] All =
        {
            TwoWireSmoke, TwoWireSmokeTrouble, NoEntryDelay,
            AcPowerTrouble, PanelBatteryTrouble, PanelTrouble
        };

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
            AcPowerTrouble => new ZoneState
            {
                ZoneNumber = zoneNumber,
                DisplayNameLine1 = "AC Power Trouble",
                VirtualDeviceClass = "safety"
            },
            PanelBatteryTrouble => new ZoneState
            {
                ZoneNumber = zoneNumber,
                DisplayNameLine1 = "Panel Battery Trouble",
                VirtualDeviceClass = "safety"
            },
            PanelTrouble => new ZoneState
            {
                ZoneNumber = zoneNumber,
                DisplayNameLine1 = "Panel Trouble",
                VirtualDeviceClass = "safety"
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

        /// <summary>
        /// Recomputes the catch-all "Panel Trouble" zone: on while any decoded trouble
        /// is active or the panel's partition trouble flag is set.
        /// </summary>
        public static void RefreshPanelTrouble(IPanelStateService service, string sessionId, DateTime at)
        {
            var session = service.GetSession(sessionId);
            if (session is null) return;

            bool active;
            lock (session.ActiveTroubleCodes)
                active = session.ActiveTroubleCodes.Count > 0 || session.PartitionTroubleFlag;

            Set(service, sessionId, PanelTrouble, active, at);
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
