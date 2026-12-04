using System;
using System.Collections.Generic;

namespace Cloudland.APM.DTO;

public class BatchMatrixUpdateDTO
{
    public List<Guid>? RoomConstantIds { get; set; }
    public List<Guid>? UnionConstantIds { get; set; }
    public List<Guid>? InspectorConstantIds { get; set; }
}

