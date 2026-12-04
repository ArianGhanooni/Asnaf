using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Notifications.Base;

public record AddedNotification<T>(T Entity) : INotification;

