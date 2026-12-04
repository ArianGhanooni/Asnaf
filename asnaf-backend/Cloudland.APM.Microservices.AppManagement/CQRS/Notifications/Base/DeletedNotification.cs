using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Notifications.Base;

public record DeletedNotification<T>(T Entity) : INotification;

