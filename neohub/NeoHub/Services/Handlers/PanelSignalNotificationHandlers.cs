using DSC.TLink.ITv2.MediatR;
using DSC.TLink.ITv2.Messages;
using MediatR;
using NeoHub.Services.Models;

namespace NeoHub.Services.Handlers
{
    /// <summary>
    /// Non-zone alarms (0x0841). Type 3 is the PGM2 2-wire smoke input, which
    /// drives the "2-Wire Smoke" virtual zone. Other types are only logged.
    /// </summary>
    public class NonZoneAlarmNotificationHandler
        : INotificationHandler<SessionNotification<NotificationNonZoneAlarmStatus>>
    {
        private readonly IPanelStateService _service;
        private readonly ILogger<NonZoneAlarmNotificationHandler> _logger;

        public NonZoneAlarmNotificationHandler(
            IPanelStateService service,
            ILogger<NonZoneAlarmNotificationHandler> logger)
        {
            _service = service;
            _logger = logger;
        }

        public Task Handle(
            SessionNotification<NotificationNonZoneAlarmStatus> notification,
            CancellationToken cancellationToken)
        {
            var msg = notification.MessageData;

            _logger.LogInformation(
                "Non-zone alarm: type {Type}, {State}, data {Data} (Session: {SessionId})",
                msg.AlarmType, msg.Active == true ? "ACTIVE" : "restored",
                Convert.ToHexString(msg.Data), notification.SessionId);

            if (msg.AlarmType == NotificationNonZoneAlarmStatus.TwoWireSmokeAlarmType && msg.Active is bool active)
            {
                VirtualZones.Set(_service, notification.SessionId,
                    VirtualZones.TwoWireSmoke, active, notification.ReceivedAt);
            }

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Trouble notifications (0x0823). Known panel trouble codes drive their own
    /// virtual zones (AC power, panel battery, 2-wire smoke loop); every decoded
    /// trouble, known or not, also drives the catch-all "Panel Trouble" zone.
    /// </summary>
    public class TroubleDetailNotificationHandler
        : INotificationHandler<SessionNotification<NotificationTroubleDetail>>
    {
        private readonly IPanelStateService _service;
        private readonly ILogger<TroubleDetailNotificationHandler> _logger;

        public TroubleDetailNotificationHandler(
            IPanelStateService service,
            ILogger<TroubleDetailNotificationHandler> logger)
        {
            _service = service;
            _logger = logger;
        }

        public Task Handle(
            SessionNotification<NotificationTroubleDetail> notification,
            CancellationToken cancellationToken)
        {
            var msg = notification.MessageData;
            var sessionId = notification.SessionId;
            var code = msg.PanelTroubleCode;

            byte? zoneNumber = code switch
            {
                NotificationTroubleDetail.AcPowerFailCode => VirtualZones.AcPowerTrouble,
                NotificationTroubleDetail.PanelBatteryCode => VirtualZones.PanelBatteryTrouble,
                NotificationTroubleDetail.TwoWireSmokeLoopCode => VirtualZones.TwoWireSmokeTrouble,
                _ => null
            };

            _logger.LogInformation(
                "Trouble {State}: data {Data}{Known} (Session: {SessionId})",
                msg.Active == true ? "present" : "restored",
                Convert.ToHexString(msg.Data),
                code is byte c ? $" (code 0x{c:X2}{(zoneNumber is null ? ", not mapped" : "")})" : " (layout not decoded)",
                sessionId);

            if (code is not byte troubleCode || msg.Active is not bool active)
                return Task.CompletedTask;

            if (zoneNumber is byte zone)
                VirtualZones.Set(_service, sessionId, zone, active, notification.ReceivedAt);

            var session = _service.GetSession(sessionId);
            if (session is not null)
            {
                lock (session.ActiveTroubleCodes)
                {
                    if (active) session.ActiveTroubleCodes.Add(troubleCode);
                    else session.ActiveTroubleCodes.Remove(troubleCode);
                }
                VirtualZones.RefreshPanelTrouble(_service, sessionId, notification.ReceivedAt);
            }

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Partition trouble flag (0x023F): feeds the catch-all "Panel Trouble" zone.
    /// </summary>
    public class PartitionTroubleNotificationHandler
        : INotificationHandler<SessionNotification<NotificationPartitionTroubleStatus>>
    {
        private readonly IPanelStateService _service;
        private readonly ILogger<PartitionTroubleNotificationHandler> _logger;

        public PartitionTroubleNotificationHandler(
            IPanelStateService service,
            ILogger<PartitionTroubleNotificationHandler> logger)
        {
            _service = service;
            _logger = logger;
        }

        public Task Handle(
            SessionNotification<NotificationPartitionTroubleStatus> notification,
            CancellationToken cancellationToken)
        {
            var msg = notification.MessageData;

            _logger.LogInformation(
                "Partition {Partition} trouble flag: {State}, data {Data} (Session: {SessionId})",
                msg.Partition, msg.TroublePresent, Convert.ToHexString(msg.Data), notification.SessionId);

            if (msg.Partition != 1 || msg.TroublePresent is not bool present)
                return Task.CompletedTask;

            _service.UpdateSession(notification.SessionId, s => s.PartitionTroubleFlag = present);
            VirtualZones.RefreshPanelTrouble(_service, notification.SessionId, notification.ReceivedAt);

            return Task.CompletedTask;
        }
    }
}
