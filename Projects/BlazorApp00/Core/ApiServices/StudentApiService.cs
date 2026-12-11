using Authorization;
using Entities;

namespace ApiServices;

public sealed class StudentApiService(
    ApiService api,
    OperationAuthorization authorization,
    StudentApiDefinition definition)
    : EntityApiService<Student, StudentApiInput, StudentApiRow>(api, authorization, definition)
{
    // Öğrenci formuna özel bölüm seçenekleri.
    public async Task<DepartmentApiRow[]> GetDepartmentsAsync()
    {
        await Authorization.RequireAdministratorAsync();
        return await Api.GetAsync<DepartmentApiRow[]>(definition.Route + "/departments");
    }
}
