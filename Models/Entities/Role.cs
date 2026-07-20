namespace SparepartApi.Models.Entities;

// RoleName: "System Admin" | "Audit" | "Staff" (per User Matrix.xlsx — Technician has no Web login)
public class Role
{
    public long RoleId { get; set; }
    public string RoleName { get; set; } = null!;
}
