using Entities;

namespace ApiServices;

public sealed class StudentApiDefinition : EntityApiDefinition<Student, StudentApiInput, StudentApiRow>
{
    public const string RoutePath = "api/students";
    public override string Route => RoutePath;
    public override string GetProcedure => "School.Sp_Get_Students";
    public override string SetProcedure => "School.Sp_Set_Students";
    public override string SearchField => nameof(Student.FirstName);
    public override IReadOnlyList<string> Fields { get; } =
    [nameof(Student.Id), nameof(Student.FirstName), nameof(Student.LastName), nameof(Student.Gender), nameof(Student.DepartmentId)];

    public override StudentApiInput Input(Student entity) => new()
    {
        FirstName = entity.FirstName,
        LastName = entity.LastName,
        Gender = entity.Gender,
        DepartmentId = entity.DepartmentId
    };

    public override Student Entity(StudentApiInput input) => new()
    {
        FirstName = input.FirstName,
        LastName = input.LastName,
        Gender = input.Gender,
        DepartmentId = input.DepartmentId
    };

    public override Student EntityFromRow(StudentApiRow row) => new()
    {
        Id = row.Id,
        FirstName = row.FirstName,
        LastName = row.LastName,
        Gender = row.Gender,
        DepartmentId = row.DepartmentId,
        ImagePath = row.ImagePath,
        CreatedBy = row.CreatedBy,
        CreatedDateTime = row.CreatedDateTime
    };

    public override StudentApiRow Row(Student entity) => new()
    {
        Id = entity.Id,
        FirstName = entity.FirstName,
        LastName = entity.LastName,
        Gender = entity.Gender,
        DepartmentId = entity.DepartmentId,
        ImagePath = entity.ImagePath,
        CreatedBy = entity.CreatedBy,
        CreatedDateTime = entity.CreatedDateTime
    };
}
