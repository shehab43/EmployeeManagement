using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Departments;
using MediatR;

namespace Application.UseCases.Departments.Queries.GetDepartments;

public sealed record DepartmentDetail(Guid Id, string Name);
public sealed record GetDepartmentsQuery : IRequest<Result<IReadOnlyList<DepartmentDetail>>>;

public sealed class GetDepartmentsQueryHandler(IGenericRepository<Department> departments)
    : IRequestHandler<GetDepartmentsQuery, Result<IReadOnlyList<DepartmentDetail>>>
{
    public async Task<Result<IReadOnlyList<DepartmentDetail>>> Handle(GetDepartmentsQuery request, CancellationToken cancellationToken) =>
        Result.Success<IReadOnlyList<DepartmentDetail>>((await departments.GetAllAsync(cancellationToken))
            .OrderBy(department => department.Name).ThenBy(department => department.Id)
            .Select(department => new DepartmentDetail(department.Id, department.Name)).ToArray());
}
