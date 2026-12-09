using DSC.TLink.ITv2.MediatR;
using DSC.TLink.ITv2.Messages;
using MediatR;
using NeoHub.Services.Models;

namespace NeoHub.Services.Handlers
{
    /// <summary>
    /// Tracks the partition siren so Home Assistant sees "triggered" live,
    /// for any alarm type (burglary, fire, 2-wire smoke, CO, ...).
    /// </summary>
    public class AudibleBellNotificationHandler
        : INotificationHandler<SessionNotification<NotificationPartitionAudibleBell>>
    {
        private readonly IPanelStateService _service;
        private readonly ILogger<AudibleBellNotificationHandler> _logger;

        public AudibleBellNotificationHandler(
            IPanelStateService service,
            ILogger<AudibleBellNotificationHandler> logger)
        {
            _service = service;
            _logger = logger;
        }

        public Task Handle(
            SessionNotification<NotificationPartitionAudibleBell> notification,
            CancellationToken cancellationToken)
        {
            var msg = notification.MessageData;
            var sessionId = notification.SessionId;

            if (msg.Partition is not int partitionNumber || partitionNumber < 1 || partitionNumber > 255
                || msg.BellActive is not bool active)
            {
                _logger.LogWarning("Unrecognized audible bell payload: {Data}", Convert.ToHexString(msg.Data));
                return Task.CompletedTask;
            }

            _logger.LogInformation("Partition {Partition} siren {State} (Session: {SessionId})",
                partitionNumber, active ? "ON" : "OFF", sessionId);

            var partition = _service.GetPartition(sessionId, (byte)partitionNumber)
                ?? new PartitionState { PartitionNumber = (byte)partitionNumber };

            partition.AlarmActive = active;
            partition.LastUpdated = notification.ReceivedAt;

            _service.UpdatePartition(sessionId, partition);

            return Task.CompletedTask;
        }
    }
}
