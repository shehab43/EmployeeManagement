using Domain.Abstractions.Contracts;
using Domain.Entities.Employees;
using Infrastructure.Database;

namespace Infrastructure.Repositorys;

public sealed class EmployeePayComponentRepository(ApplicationDbContext context)
    : GenericRepository<EmployeePayComponent>(context), IEmployeePayComponentRepository;
