using Application.UseCases.Departments.Queries.GetDepartments;
using Application.UseCases.Employees.Queries.GetEmployees;
using Application.UseCases.Employees.Queries.GetPayComponentTypes;
using AutoMapper;
using Domain.Entities.Departments;
using Domain.Entities.Employees;

namespace Application.Mappings;

public sealed class ListQueryProfile : Profile
{
    public ListQueryProfile()
    {
        CreateProjection<Employee, EmployeeSummary>()
            .ForCtorParam(nameof(EmployeeSummary.DepartmentName), options => options.MapFrom(employee => employee.Department.Name))
            .ForCtorParam(nameof(EmployeeSummary.Status), options => options.MapFrom(employee => employee.Status.ToString()));
        CreateProjection<Department, DepartmentDetail>();
        CreateProjection<PayComponentType, PayComponentTypeDetail>()
            .ForCtorParam(nameof(PayComponentTypeDetail.Kind), options => options.MapFrom(type => type.Kind.ToString()));
    }
}
