using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Behaviours;

namespace Cloudland.Asnaf.Microservice.CQRS.Inspectors.Commands;

public sealed record UpdateInspectorLocationCommand(UpdateInspectorLocationDTO Payload) : ICommand<bool>;

