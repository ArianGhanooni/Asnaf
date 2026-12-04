namespace Cloudland.APM.DTO;

public class MatrixRolePermissionsDTO
{
    public bool Admin { get; set; } = true;
    public bool Room { get; set; }
    public bool Union { get; set; }
    public bool Inspector { get; set; }
}

