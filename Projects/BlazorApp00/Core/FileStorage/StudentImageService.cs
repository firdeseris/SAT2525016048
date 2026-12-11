using Authorization;
using Entities;
using UnitOfWorks;

namespace FileStorage;

public sealed class StudentImageService(IUnitOfWork uow, OperationAuthorization authorization)
    : EntityImageService<Student>(uow, authorization)
{
    protected override string SaveProcedure => "School.Sp_Set_Student_ImagePath";
    public override string? GetPath(Student entity) => entity.ImagePath;
    public override void SetPath(Student entity, string? path) => entity.ImagePath = path;
}
