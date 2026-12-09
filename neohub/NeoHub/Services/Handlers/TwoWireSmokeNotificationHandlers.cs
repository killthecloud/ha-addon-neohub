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
    /// Trouble notifications (0x0823). The PGM2 2-wire smoke loop trouble drives
    /// the "2-Wire Smoke Trouble" virtual zone. Other troubles are only logged.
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

            _logger.LogInformation(
                "Trouble {State}: data {Data}{Known} (Session: {SessionId})",
                msg.Active == true ? "present" : "restored",
                Convert.ToHexString(msg.Data),
                msg.IsTwoWireSmokeTrouble ? " (2-wire smoke loop)" : "",
                notification.SessionId);

            if (msg.IsTwoWireSmokeTrouble && msg.Active is bool active)
            {
                VirtualZones.Set(_service, notification.SessionId,
                    VirtualZones.TwoWireSmokeTrouble, active, notification.ReceivedAt);
            }

            return Task.CompletedTask;
        }
    }
}
