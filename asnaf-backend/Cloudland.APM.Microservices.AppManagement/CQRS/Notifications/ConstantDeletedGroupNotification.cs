using System.Collections.Generic;
using Cloudland.APM.DTO;
using Cloudland.APM.Microservices.AppManagement.CQRS.Notifications.Base;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Notifications;

public sealed record ConstantDeletedGroupNotification(IEnumerable<ConstantDTO> Entities)
    : DeletedMultipleNotification<ConstantDTO>(Entities);

