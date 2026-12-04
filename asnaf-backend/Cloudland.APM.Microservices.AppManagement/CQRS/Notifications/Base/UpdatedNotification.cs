using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Notifications.Base;

public record UpdatedNotification<T>(T Entity) : INotification;

