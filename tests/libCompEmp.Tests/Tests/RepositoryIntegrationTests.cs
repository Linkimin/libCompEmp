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
