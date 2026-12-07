using Xunit;

namespace libCompEmp.Tests;

public class RepositoryIntegrationTests
{
    [Fact]
    public void CompaniesAndEmployees_AreAvailableInSameContext()
    {
        using var context = new ApplicationContext();
        var repository = new Repository(context);
        using var factory = new CEFactory(repository);
        repository.FactoryRegistration(factory);

        var north = repository.AddCompany("Север")!;
        var south = repository.AddCompany("Юг")!;
        var ivan = repository.AddEmployee("Иван", north)!;
        var maria = repository.AddEmployee("Мария", north.Id)!;
        var oleg = repository.AddEmployee("Олег", south.Id)!;

        Assert.Equal(new[] { north, south }, context.Companies);
        Assert.Same(north, repository.GetCompany(north.Id));
        Assert.Same(south, repository.GetCompany(south.Id));
        Assert.Same(north, ivan.Company);
        Assert.Same(north, maria.Company);
        Assert.Same(south, oleg.Company);
        Assert.Equal(1, ivan.Id);
        Assert.Equal(1, oleg.Id);
        Assert.Same(ivan, repository.GetEmployee(ivan.Id, north.Id));
        Assert.Same(maria, repository.GetEmployee(maria.Id, north.Id));
        Assert.Same(oleg, repository.GetEmployee(oleg.Id, south.Id));
        Assert.Equal(new[] { ivan, maria }, repository.GetEmployees(north));
        Assert.Same(oleg, Assert.Single(repository.GetEmployees(south)));
    }

    [Fact]
    public void RemoveCompany_DisconnectsAllItsEmployeesAndPreservesOtherCompany()
    {
        using var context = new ApplicationContext();
        var repository = new Repository(context);
        using var factory = new CEFactory(repository);
        repository.FactoryRegistration(factory);
        var north = repository.AddCompany("Север")!;
        var south = repository.AddCompany("Юг")!;
        var ivan = repository.AddEmployee("Иван", north)!;
        var maria = repository.AddEmployee("Мария", north)!;
        var oleg = repository.AddEmployee("Олег", south)!;

        repository.RemoveCompany(north);

        Assert.Same(south, Assert.Single(context.Companies));
        Assert.Null(repository.GetCompany(north.Id));
        Assert.Null(repository.GetEmployee(ivan.Id, north.Id));
        Assert.Null(repository.GetEmployee(maria.Id, north.Id));
        Assert.Empty(north.Employees);
        Assert.Null(ivan.Company);
        Assert.Null(maria.Company);
        Assert.Same(oleg, repository.GetEmployee(oleg.Id, south.Id));
        Assert.Same(south, oleg.Company);
    }

    [Fact]
    public void FactoryRegistration_OtherContext_KeepsPreviousFactory()
    {
        using var context = new ApplicationContext();
        using var otherContext = new ApplicationContext();
        var repository = new Repository(context);
        using var factory = new CEFactory(repository);
        using var otherFactory = new CEFactory(new Repository(otherContext));
        repository.FactoryRegistration(factory);

        Assert.Throws<ArgumentException>(() => repository.FactoryRegistration(otherFactory));

        var company = repository.AddCompany("Север");
        Assert.NotNull(company);
        Assert.Same(company, Assert.Single(context.Companies));
        Assert.Empty(otherContext.Companies);
    }

    [Fact]
    public void RemovedCompany_CannotChangeCompanyWithReusedId()
    {
        using var context = new ApplicationContext();
        var repository = new Repository(context);
        using var factory = new CEFactory(repository);
        var old = factory.CreateCompany("Север");
        repository.RemoveCompany(old);
        var current = factory.CreateCompany("Юг");
        Assert.Equal(old.Id, current.Id);

        var result = repository.UpdateCompany(old);
        repository.RemoveCompany(old);

        Assert.Null(result);
        Assert.Equal("Юг", current.Name);
        Assert.Same(current, Assert.Single(context.Companies));
    }

    [Fact]
    public void RemovedEmployee_CannotChangeEmployeeWithReusedId()
    {
        using var context = new ApplicationContext();
        var repository = new Repository(context);
        using var factory = new CEFactory(repository);
        var company = factory.CreateCompany("Север");
        var old = factory.CreateEmployee("Иван", company)!;
        repository.RemoveEmployee(old, company);
        var current = factory.CreateEmployee("Мария", company)!;
        Assert.Equal(old.Id, current.Id);

        var result = repository.UpdateEmployee(old, company);
        repository.RemoveEmployee(old, company);

        Assert.Null(result);
        Assert.Equal("Мария", current.Name);
        Assert.Same(current, Assert.Single(company.Employees));
        Assert.Same(company, current.Company);
    }

    [Fact]
    public void CreateEmployee_RejectsRemovedAndForeignCompaniesWithMatchingId()
    {
        using var context = new ApplicationContext();
        using var otherContext = new ApplicationContext();
        var repository = new Repository(context);
        using var factory = new CEFactory(repository);
        using var otherFactory = new CEFactory(new Repository(otherContext));
        var old = factory.CreateCompany("Север");
        repository.RemoveCompany(old);
        var current = factory.CreateCompany("Юг");
        var foreign = otherFactory.CreateCompany("Восток");
        Assert.Equal(current.Id, old.Id);
        Assert.Equal(current.Id, foreign.Id);

        var byOld = factory.CreateEmployee("Иван", old);
        var byForeign = factory.CreateEmployee("Мария", foreign);

        Assert.Null(byOld);
        Assert.Null(byForeign);
        Assert.Empty(current.Employees);
        Assert.Empty(old.Employees);
        Assert.Empty(foreign.Employees);
    }

    [Fact]
    public void SeparateObjectsWithCurrentIds_CanUpdateAndRemoveStoredRecords()
    {
        using var context = new ApplicationContext();
        var repository = new Repository(context);
        using var factory = new CEFactory(repository);
        var oldCompany = factory.CreateCompany("Восток");
        repository.RemoveCompany(oldCompany);
        var company = factory.CreateCompany("Север");
        var oldEmployee = factory.CreateEmployee("Мария", company)!;
        repository.RemoveEmployee(oldEmployee, company);
        var employee = factory.CreateEmployee("Иван", company)!;
        Assert.Equal(oldCompany.Id, company.Id);
        Assert.Equal(oldEmployee.Id, employee.Id);
        var companyChanges = new Company("Юг", company.Id);
        var employeeChanges = new Employee("Пётр", employee.Id, company.Id);

        Assert.Same(company, repository.UpdateCompany(companyChanges));
        Assert.Same(employee, repository.UpdateEmployee(employeeChanges, company));
        Assert.Equal("Юг", company.Name);
        Assert.Equal("Пётр", employee.Name);

        repository.RemoveEmployee(employeeChanges, company);
        Assert.Empty(company.Employees);
        Assert.Null(employee.Company);

        var nextEmployee = factory.CreateEmployee("Анна", company)!;
        Assert.Equal(employeeChanges.Id, nextEmployee.Id);
        Assert.Null(repository.UpdateEmployee(employeeChanges, company));
        repository.RemoveEmployee(employeeChanges, company);
        Assert.Equal("Анна", nextEmployee.Name);
        Assert.Same(nextEmployee, Assert.Single(company.Employees));

        repository.RemoveCompany(companyChanges);
        Assert.Empty(context.Companies);

        var nextCompany = factory.CreateCompany("Запад");
        Assert.Equal(companyChanges.Id, nextCompany.Id);
        Assert.Null(repository.UpdateCompany(companyChanges));
        repository.RemoveCompany(companyChanges);
        Assert.Equal("Запад", nextCompany.Name);
        Assert.Same(nextCompany, Assert.Single(context.Companies));
    }

    [Fact]
    public void CompanyLoadedIntoContext_CannotChangeItsReplacement()
    {
        using var context = new ApplicationContext();
        var repository = new Repository(context);
        var old = new Company("Север", 1);
        context.Companies.Add(old);
        var current = new Company("Юг", old.Id);
        repository.AddCompanies(new List<Company> { current });

        var result = repository.UpdateCompany(old);
        repository.RemoveCompany(old);

        Assert.Null(result);
        Assert.Equal("Юг", current.Name);
        Assert.Same(current, Assert.Single(context.Companies));
    }

    [Fact]
    public void EmployeeLoadedIntoRoster_CannotChangeEmployeeAfterCompanyRemoval()
    {
        using var context = new ApplicationContext();
        var repository = new Repository(context);
        using var factory = new CEFactory(repository);
        var former = factory.CreateCompany("Север");
        var old = new Employee("Иван", 1, former);
        former.Employees.Add(old);
        repository.RemoveCompany(former);
        var company = factory.CreateCompany("Юг");
        var current = factory.CreateEmployee("Мария", company)!;
        Assert.Equal(old.Id, current.Id);
        Assert.Equal(old.CompanyId, company.Id);

        var result = repository.UpdateEmployee(old, company);
        repository.RemoveEmployee(old, company);

        Assert.Null(result);
        Assert.Equal("Мария", current.Name);
        Assert.Same(current, Assert.Single(company.Employees));
        Assert.Null(old.Company);
    }

    [Fact]
    public void EmployeeFromOtherCompany_CannotChangeEmployeeWithSameLocalId()
    {
        using var context = new ApplicationContext();
        var repository = new Repository(context);
        using var factory = new CEFactory(repository);
        var north = factory.CreateCompany("Север");
        var south = factory.CreateCompany("Юг");
        var ivan = factory.CreateEmployee("Иван", north)!;
        var maria = factory.CreateEmployee("Мария", south)!;
        Assert.Equal(ivan.Id, maria.Id);

        var result = repository.UpdateEmployee(maria, north);
        repository.RemoveEmployee(maria, north);

        Assert.Null(result);
        Assert.Equal("Иван", ivan.Name);
        Assert.Same(ivan, Assert.Single(north.Employees));
        Assert.Same(maria, Assert.Single(south.Employees));
    }

    [Fact]
    public void EmployeeFromOtherContext_CannotChangeEmployeeWithMatchingIds()
    {
        using var context = new ApplicationContext();
        using var otherContext = new ApplicationContext();
        var repository = new Repository(context);
        using var factory = new CEFactory(repository);
        using var otherFactory = new CEFactory(new Repository(otherContext));
        var local = factory.CreateCompany("Север");
        var foreign = otherFactory.CreateCompany("Юг");
        var ivan = factory.CreateEmployee("Иван", local)!;
        var maria = otherFactory.CreateEmployee("Мария", foreign)!;
        Assert.Equal(ivan.CompanyId, maria.CompanyId);
        Assert.Equal(ivan.Id, maria.Id);

        var result = repository.UpdateEmployee(maria, local);
        repository.RemoveEmployee(maria, local);

        Assert.Null(result);
        Assert.Equal("Иван", ivan.Name);
        Assert.Same(ivan, Assert.Single(local.Employees));
        Assert.Same(maria, Assert.Single(foreign.Employees));
    }

    [Fact]
    public void DisposedFactory_RejectsEachCreationMethod()
    {
        using var context = new ApplicationContext();
        var repository = new Repository(context);
        using var factory = new CEFactory(repository);
        var company = factory.CreateCompany("Север");

        factory.Dispose();

        Assert.Throws<ObjectDisposedException>(() => factory.CreateCompany("Юг"));
        Assert.Throws<ObjectDisposedException>(() => factory.CreateEmployee("Иван", company));
        Assert.Throws<ObjectDisposedException>(() => factory.CreateEmployee("Иван", company.Id));
        Assert.Same(company, Assert.Single(context.Companies));
        Assert.Empty(company.Employees);
    }
}
