using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Departments;
using MediatR;
using Application.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Application.UseCases.Departments.Queries.GetDepartments;

public sealed record DepartmentDetail(Guid Id, string Name);
public sealed record GetDepartmentsQuery : IRequest<Result<IReadOnlyList<DepartmentDetail>>>;

public sealed class GetDepartmentsQueryHandler(IDepartmentRepository departments)
    : IRequestHandler<GetDepartmentsQuery, Result<IReadOnlyList<DepartmentDetail>>>
{
    public async Task<Result<IReadOnlyList<DepartmentDetail>>> Handle(GetDepartmentsQuery request, CancellationToken cancellationToken) =>
        Result.Success<IReadOnlyList<DepartmentDetail>>(await departments.GetAll()
            .OrderBy(department => department.Name).ThenBy(department => department.Id)
            .Project<DepartmentDetail>().ToListAsync(cancellationToken));
}
