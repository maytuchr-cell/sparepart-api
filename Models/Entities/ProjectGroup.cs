namespace SparepartApi.Models.Entities;

// Purpose unconfirmed per dbFinal3.xlsx itself ("ต้องตรวจสอบกับแหล่งข้อมูลเพิ่ม") — kept as a bare entity pending confirmation.
public class ProjectGroup
{
    public long ProjectGroupId { get; set; }
    public string ProjectGroupName { get; set; } = null!;
}
