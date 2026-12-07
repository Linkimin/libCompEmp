using Xunit;

namespace libCompEmp.Tests;

public class EmployeeTests : IDisposable
{
    private readonly ApplicationContext context = new();
    private readonly Repository repository;
    private readonly CEFactory factory;
    private readonly Company company;

    public EmployeeTests()
    {
        repository = new Repository(context);
        factory = new CEFactory(repository);
        repository.FactoryRegistration(factory);
        company = factory.CreateCompany("Север");
    }

    [Fact]
    public void AddEmployee_WithoutFactory_ReturnsNull()
    {
        var unregistered = new Repository(context);

        var byCompany = unregistered.AddEmployee("Ivan", company);
        var byId = unregistered.AddEmployee("Ivan", company.Id);

        Assert.Null(byCompany);
        Assert.Null(byId);
        Assert.Empty(company.Employees);
    }

    [Fact]
    public void AddEmployee_ByCompany_LinksEmployeeToCompany()
    {
        var employee = repository.AddEmployee("Ivan", company);

        Assert.NotNull(employee);
        Assert.Equal("Ivan", employee.Name);
        Assert.Equal(company.Id, employee.CompanyId);
        Assert.Same(company, employee.Company);
        Assert.Same(employee, Assert.Single(company.Employees));
    }

    [Fact]
    public void AddEmployee_ByCompanyId_LinksEmployeeToCompany()
    {
        var employee = repository.AddEmployee("Petrov", company.Id);

        Assert.NotNull(employee);
        Assert.Equal("Petrov", employee.Name);
        Assert.Equal(company.Id, employee.CompanyId);
        Assert.Same(company, employee.Company);
        Assert.Same(employee, Assert.Single(company.Employees));
    }

    [Fact]
    public void AddEmployee_UnknownCompany_ReturnsNull()
    {
        var other = new Company("Юг", 15);

        var byCompany = repository.AddEmployee("Иван", other);
        var byId = repository.AddEmployee("Иван", other.Id);

        Assert.Null(byCompany);
        Assert.Null(byId);
        Assert.Empty(other.Employees);
        Assert.Empty(company.Employees);
    }

    [Fact]
    public void AddEmployee_WhiteSpaceName_ReturnsNull()
    {
        var result = repository.AddEmployee("  ", company);

        Assert.Null(result);
        Assert.Empty(company.Employees);
    }

    [Fact]
    public void AddEmployee_AssignsConsecutiveIdsWithinCompany()
    {
        var first = repository.AddEmployee("Иван", company)!;
        var second = repository.AddEmployee("Мария", company)!;

        Assert.Equal(1, first.Id);
        Assert.Equal(2, second.Id);
    }

    [Fact]
    public void GetEmployees_ReturnsEmployeesOfSelectedCompany()
    {
        var first = repository.AddEmployee("Иван", company)!;
        var second = repository.AddEmployee("Мария", company)!;
        var other = factory.CreateCompany("Юг");
        repository.AddEmployee("Олег", other);

        var employees = repository.GetEmployees(company).ToList();

        Assert.Equal(2, employees.Count);
        Assert.Contains(first, employees);
        Assert.Contains(second, employees);
    }

    [Fact]
    public void GetEmployee_ById_ReturnsStoredEmployee()
    {
        var employee = repository.AddEmployee("Иван", company)!;

        var result = repository.GetEmployee(employee.Id, company.Id);

        Assert.Same(employee, result);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, -1)]
    [InlineData(30, 1)]
    [InlineData(1, 30)]
    public void GetEmployee_UnknownIds_ReturnNull(int employeeId, int companyId)
    {
        repository.AddEmployee("Иван", company);

        var result = repository.GetEmployee(employeeId, companyId);

        Assert.Null(result);
    }

    [Fact]
    public void UpdateEmployee_ChangesNameAndKeepsId()
    {
        var employee = repository.AddEmployee("Иван", company)!;
        int id = employee.Id;
        var changes = new Employee("Иван Петров", id, company.Id);

        var result = repository.UpdateEmployee(changes, company);

        Assert.Same(employee, result);
        Assert.Equal("Иван Петров", employee.Name);
        Assert.Equal(id, employee.Id);
        Assert.Same(company, employee.Company);
    }

    [Fact]
    public void RemoveEmployee_RemovesOnlySelectedEmployee()
    {
        var first = repository.AddEmployee("Иван", company)!;
        var second = repository.AddEmployee("Мария", company)!;

        repository.RemoveEmployee(first, company);

        Assert.Same(second, Assert.Single(company.Employees));
        Assert.Null(repository.GetEmployee(first.Id, company.Id));
    }

    [Fact]
    public void AddEmployees_ReplacesEmployeesAndReturnsCount()
    {
        repository.AddEmployee("Иван", company);
        var first = new Employee("Нина", 4, company);
        var second = new Employee("Олег", 7, company);

        int count = repository.AddEmployees(new List<Employee> { first, second }, company);

        Assert.Equal(2, count);
        Assert.Equal(new[] { first, second }, company.Employees);
        Assert.Equal(8, repository.AddEmployee("Мария", company)!.Id);
    }

    [Fact]
    public void AddEmployees_DuplicateEmployeeIds_PreservesBothCompanies()
    {
        var other = factory.CreateCompany("Юг");
        var first = factory.CreateEmployee("Иван", company)!;
        var second = factory.CreateEmployee("Мария", other)!;

        Assert.Throws<ArgumentException>(() =>
            repository.AddEmployees(new List<Employee> { first, second }, company));

        Assert.Same(first, Assert.Single(company.Employees));
        Assert.Same(second, Assert.Single(other.Employees));
        Assert.Same(company, first.Company);
        Assert.Same(other, second.Company);
        Assert.Equal(company.Id, first.CompanyId);
        Assert.Equal(other.Id, second.CompanyId);
    }

    [Fact]
    public void AddEmployees_OwnCompanies_MoveEmployeeAndReleasePreviousRoster()
    {
        var old = factory.CreateEmployee("Иван", company)!;
        var other = factory.CreateCompany("Юг");
        var incoming = factory.CreateEmployee("Мария", other)!;
        var detached = new Employee("Олег", 3, 10);

        int count = repository.AddEmployees(new List<Employee> { incoming, detached }, company);

        Assert.Equal(2, count);
        Assert.Empty(other.Employees);
        Assert.Equal(new[] { incoming, detached }, company.Employees);
        Assert.Null(old.Company);
        Assert.Same(company, incoming.Company);
        Assert.Same(company, detached.Company);
        Assert.Equal(company.Id, incoming.CompanyId);
        Assert.Equal(company.Id, detached.CompanyId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddEmployees_NonpositiveId_PreservesCurrentRoster(int id)
    {
        var ivan = factory.CreateEmployee("Иван", company)!;
        var incoming = new Employee("Мария", id, company.Id);

        Assert.ThrowsAny<ArgumentException>(() =>
            repository.AddEmployees(new List<Employee> { incoming }, company));

        Assert.Same(ivan, Assert.Single(company.Employees));
        Assert.Same(company, ivan.Company);
        Assert.Null(incoming.Company);
    }

    [Fact]
    public void AddEmployees_ForeignEmployee_PreservesBothRosters()
    {
        var ivan = factory.CreateEmployee("Иван", company)!;
        using var otherContext = new ApplicationContext();
        using var otherFactory = new CEFactory(new Repository(otherContext));
        var other = otherFactory.CreateCompany("Юг");
        var maria = otherFactory.CreateEmployee("Мария", other)!;
        var detached = new Employee("Олег", 5, company.Id);

        Assert.ThrowsAny<ArgumentException>(() =>
            repository.AddEmployees(new List<Employee> { detached, maria }, company));

        Assert.Same(ivan, Assert.Single(company.Employees));
        Assert.Same(company, ivan.Company);
        Assert.Null(detached.Company);
        Assert.Same(maria, Assert.Single(other.Employees));
        Assert.Same(other, maria.Company);
        Assert.Equal(other.Id, maria.CompanyId);
    }

    [Fact]
    public void AddEmployees_EmptyList_ClearsEmployees()
    {
        repository.AddEmployee("Иван", company);

        int count = repository.AddEmployees(new List<Employee>(), company);

        Assert.Equal(0, count);
        Assert.Empty(company.Employees);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Employee_RejectsEmptyNameInBothConstructors(string? name)
    {
        Assert.Throws<ArgumentException>(() => new Employee(name!, 1, company));
        Assert.Throws<ArgumentException>(() => new Employee(name!, 1, company.Id));
    }

    public void Dispose()
    {
        factory.Dispose();
        context.Dispose();
    }
}
