using System.Threading.Channels;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Services.Interfaces;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class NotificationQueue : INotificationQueue
{
    private readonly Channel<NotificationDispatchMessage> _queue;

    public NotificationQueue()
    {
        _queue = Channel.CreateUnbounded<NotificationDispatchMessage>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });
    }

    public ValueTask QueueAsync(NotificationDispatchMessage message, CancellationToken cancellationToken = default)
    {
        return _queue.Writer.WriteAsync(message, cancellationToken);
    }

    public ValueTask<NotificationDispatchMessage> DequeueAsync(CancellationToken cancellationToken)
    {
        return _queue.Reader.ReadAsync(cancellationToken);
    }
}
