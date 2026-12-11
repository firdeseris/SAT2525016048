using ApiServices;
using DbProviders;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Controllers;

[Authorize]
[ApiController, Route(StudentApiDefinition.RoutePath)]
public sealed class StudentsController(
    IDbProvider<Student> provider,
    IDbProvider<Department> departments,
    StudentApiDefinition definition)
    : EntityApiController<Student, StudentApiInput, StudentApiRow>(provider, definition)
{
    [HttpGet("departments")]
    public async Task<ActionResult<DepartmentApiRow[]>> Departments()
    {
        try
        {
            var rows = await DbReader.ReadAllAsync(departments, "School.Sp_Get_Departments");
            return Ok(rows.Select(row => new DepartmentApiRow(row.Id, row.Name)).ToArray());
        }
        catch (InvalidOperationException)
        {
            return Problem("Bölümler okunamadı.");
        }
    }
}
