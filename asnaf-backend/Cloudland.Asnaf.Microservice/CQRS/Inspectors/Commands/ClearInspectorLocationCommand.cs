using Cloudland.Asnaf.Microservice.CQRS.Behaviours;

namespace Cloudland.Asnaf.Microservice.CQRS.Inspectors.Commands;

public sealed record ClearInspectorLocationCommand() : ICommand<bool>;
