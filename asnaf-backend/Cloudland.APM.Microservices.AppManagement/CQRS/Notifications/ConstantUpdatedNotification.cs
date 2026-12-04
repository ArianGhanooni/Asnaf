using Cloudland.APM.DTO;
using Cloudland.APM.Microservices.AppManagement.CQRS.Notifications.Base;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Notifications;

public sealed record ConstantUpdatedNotification(ConstantDTO Entity) : UpdatedNotification<ConstantDTO>(Entity);

