using Xunit;

namespace libCompEmp.Tests;

public class CompanyTests : IDisposable
{
    private readonly ApplicationContext context = new();
    private readonly Repository repository;
    private readonly CEFactory factory;

    public CompanyTests()
    {
        repository = new Repository(context);
        factory = new CEFactory(repository);
        repository.FactoryRegistration(factory);
    }

    [Fact]
    public void AddCompany_WithoutFactory_ReturnsNull()
    {
        var unregistered = new Repository(context);

        var company = unregistered.AddCompany("Test");

        Assert.Null(company);
        Assert.Empty(context.Companies);
    }

    [Fact]
    public void AddCompany_WithFactory_AddsFirstCompanyToContext()
    {
        var company = repository.AddCompany("Test");

        Assert.NotNull(company);
        Assert.Equal(1, company.Id);
        Assert.Equal("Test", company.Name);
        Assert.Same(company, Assert.Single(context.Companies));
        Assert.Empty(company.Employees);
    }

    [Fact]
    public void CreateCompany_AssignsConsecutiveIds()
    {
        var first = factory.CreateCompany("Север");
        var second = factory.CreateCompany("Юг");
        var third = factory.CreateCompany("Восток");

        Assert.Equal(1, first.Id);
        Assert.Equal(2, second.Id);
        Assert.Equal(3, third.Id);
    }

    [Fact]
    public void GetCompanies_ReturnsAllCompanies()
    {
        var first = factory.CreateCompany("Север");
        var second = factory.CreateCompany("Юг");

        var companies = repository.GetCompanies().ToList();

        Assert.Equal(2, companies.Count);
        Assert.Contains(first, companies);
        Assert.Contains(second, companies);
    }

    [Fact]
    public void GetCompany_ById_ReturnsStoredCompany()
    {
        var company = factory.CreateCompany("Север");

        var result = repository.GetCompany(company.Id);

        Assert.Same(company, result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(42)]
    public void GetCompany_UnknownId_ReturnsNull(int id)
    {
        factory.CreateCompany("Север");

        var result = repository.GetCompany(id);

        Assert.Null(result);
    }

    [Fact]
    public void UpdateCompany_ChangesNameAndKeepsId()
    {
        var company = factory.CreateCompany("Север");
        int id = company.Id;
        var changes = new Company("Север Плюс", id);

        var result = repository.UpdateCompany(changes);

        Assert.Same(company, result);
        Assert.Equal("Север Плюс", company.Name);
        Assert.Equal(id, company.Id);
    }

    [Fact]
    public void RemoveCompany_RemovesCompanyAndDisconnectsEmployee()
    {
        var company = factory.CreateCompany("Север");
        var employee = repository.AddEmployee("Иван", company)!;

        repository.RemoveCompany(company);

        Assert.DoesNotContain(company, context.Companies);
        Assert.Null(repository.GetCompany(company.Id));
        Assert.Empty(company.Employees);
        Assert.Null(employee.Company);
    }

    [Fact]
    public void AddCompanies_ReplacesCollectionAndReturnsCount()
    {
        factory.CreateCompany("Старая компания");
        var first = new Company("Север", 5);
        var second = new Company("Юг", 8);

        int count = repository.AddCompanies(new List<Company> { first, second });

        Assert.Equal(2, count);
        Assert.Equal(new[] { first, second }, context.Companies);
        Assert.Equal(9, factory.CreateCompany("Восток").Id);
    }

    [Fact]
    public void AddCompanies_DuplicateCompanyIds_PreservesContext()
    {
        var original = factory.CreateCompany("Север");
        var employee = factory.CreateEmployee("Иван", original)!;
        var first = new Company("Юг", 7);
        var second = new Company("Восток", 7);

        Assert.Throws<ArgumentException>(() =>
            repository.AddCompanies(new List<Company> { first, second }));

        Assert.Same(original, Assert.Single(context.Companies));
        Assert.Same(employee, Assert.Single(original.Employees));
        Assert.Same(original, employee.Company);
    }

    [Fact]
    public void AddCompanies_DuplicateEmployeeIdsWithinCompany_PreservesContext()
    {
        var original = factory.CreateCompany("Север");
        var employee = factory.CreateEmployee("Иван", original)!;
        var replacement = new Company("Юг", 5);
        replacement.Employees.Add(new Employee("Мария", 1, replacement));
        replacement.Employees.Add(new Employee("Олег", 1, replacement));

        Assert.Throws<ArgumentException>(() =>
            repository.AddCompanies(new List<Company> { replacement }));

        Assert.Same(original, Assert.Single(context.Companies));
        Assert.Same(employee, Assert.Single(original.Employees));
        Assert.Same(original, employee.Company);
    }

    [Fact]
    public void AddCompanies_SameEmployeeIdInDifferentCompanies_AcceptsBoth()
    {
        var first = new Company("Север", 5);
        var second = new Company("Юг", 7);
        var ivan = new Employee("Иван", 1, first);
        var maria = new Employee("Мария", 1, second);
        first.Employees.Add(ivan);
        second.Employees.Add(maria);

        int count = repository.AddCompanies(new List<Company> { first, second });

        Assert.Equal(2, count);
        Assert.Same(ivan, repository.GetEmployee(1, first.Id));
        Assert.Same(maria, repository.GetEmployee(1, second.Id));
    }

    [Fact]
    public void AddCompanies_EmptyList_ClearsContext()
    {
        factory.CreateCompany("Север");

        int count = repository.AddCompanies(new List<Company>());

        Assert.Equal(0, count);
        Assert.Empty(context.Companies);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Company_RejectsEmptyName(string? name)
    {
        Assert.Throws<ArgumentException>(() => new Company(name!, 1));
    }

    public void Dispose()
    {
        factory.Dispose();
        context.Dispose();
    }
}
