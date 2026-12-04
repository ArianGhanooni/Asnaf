using System.Collections.Generic;
using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Notifications.Base;

public record DeletedMultipleNotification<T>(IEnumerable<T> Entities) : INotification;

