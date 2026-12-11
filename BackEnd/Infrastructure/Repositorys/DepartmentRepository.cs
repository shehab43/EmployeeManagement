using Domain.Abstractions.Contracts;
using Domain.Entities.Departments;
using Infrastructure.Database;

namespace Infrastructure.Repositorys;

public sealed class DepartmentRepository(ApplicationDbContext context) : GenericRepository<Department>(context), IDepartmentRepository;
