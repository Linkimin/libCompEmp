namespace libCompEmp;

public class Repository : IRepository
{
    private CEFactory? _factory;

    public ApplicationContext Context { get; }

    public Repository(ApplicationContext context)
    {
        Context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void FactoryRegistration(CEFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (factory.Context != Context)
            throw new ArgumentException("Фабрика работает с другим контекстом.", nameof(factory));

        _factory = factory;
    }

    public Company? AddCompany(string companyName)
    {
        return _factory?.CreateCompany(companyName);
    }

    public int AddCompanies(List<Company> companieslist)
    {
        ArgumentNullException.ThrowIfNull(companieslist);
        var companyIds = new HashSet<int>();
        foreach (var company in companieslist)
        {
            ArgumentNullException.ThrowIfNull(company);
            if (!companyIds.Add(company.Id))
                throw new ArgumentException($"Повторяется ID компании: {company.Id}.", nameof(companieslist));

            CheckEmployeeIds(company.Employees);
        }

        Context.Companies.Clear();
        foreach (var company in companieslist)
            Context.Companies.Add(company);

        return Context.Companies.Count;
    }

    public Company? UpdateCompany(Company company)
    {
        ArgumentNullException.ThrowIfNull(company);
        var stored = GetCompany(company.Id);
        if (stored != null)
            stored.Name = company.Name;

        return stored;
    }

    public void RemoveCompany(Company company)
    {
        var stored = GetCompany(company?.Id ?? 0);
        if (stored == null)
            return;

        foreach (var employee in stored.Employees)
            employee.Company = null;

        stored.Employees.Clear();
        Context.Companies.Remove(stored);
    }

    public IEnumerable<Company> GetCompanies()
    {
        return Context.Companies.ToList();
    }

    public Company? GetCompany(int id)
    {
        if (id <= 0)
            return null;

        return Context.Companies.FirstOrDefault(company => company.Id == id);
    }

    public Employee? AddEmployee(string employeeName, Company company)
    {
        return _factory?.CreateEmployee(employeeName, company);
    }

    public Employee? AddEmployee(string employeeName, int companyId)
    {
        return _factory?.CreateEmployee(employeeName, companyId);
    }

    public int AddEmployees(List<Employee> emplist, Company company)
    {
        ArgumentNullException.ThrowIfNull(emplist);
        ArgumentNullException.ThrowIfNull(company);
        CheckEmployeeIds(emplist);
        var stored = GetCompany(company.Id);
        if (stored == null)
            return 0;

        // На вход может прийти тот же список, который предстоит очистить.
        var replacement = emplist.ToList();
        foreach (var employee in stored.Employees)
            employee.Company = null;

        stored.Employees.Clear();
        foreach (var employee in replacement)
        {
            if (employee.Company != null && employee.Company != stored)
                employee.Company.Employees.Remove(employee);

            employee.Company = stored;
            employee.CompanyId = stored.Id;
            stored.Employees.Add(employee);
        }

        return stored.Employees.Count;
    }

    private static void CheckEmployeeIds(List<Employee> employees)
    {
        var employeeIds = new HashSet<int>();
        foreach (var employee in employees)
        {
            ArgumentNullException.ThrowIfNull(employee);
            if (!employeeIds.Add(employee.Id))
                throw new ArgumentException($"Повторяется ID сотрудника: {employee.Id}.", nameof(employees));
        }
    }

    public Employee? UpdateEmployee(Employee employee, Company company)
    {
        ArgumentNullException.ThrowIfNull(employee);
        ArgumentNullException.ThrowIfNull(company);
        if (employee.CompanyId != company.Id)
            return null;

        var stored = GetEmployee(employee.Id, company.Id);
        if (stored != null)
            stored.Name = employee.Name;

        return stored;
    }

    public void RemoveEmployee(Employee employee, Company company)
    {
        if (employee == null || company == null || employee.CompanyId != company.Id)
            return;

        var owner = GetCompany(company.Id);
        var stored = owner?.Employees.Find(item => item.Id == employee.Id);
        if (owner == null || stored == null)
            return;

        owner.Employees.Remove(stored);
        stored.Company = null;
    }

    public IEnumerable<Employee> GetEmployees(Company company)
    {
        var stored = GetCompany(company?.Id ?? 0);
        return stored?.Employees.ToList() ?? new List<Employee>();
    }

    public Employee? GetEmployee(int employeeId, int companyId)
    {
        if (employeeId <= 0)
            return null;

        return GetCompany(companyId)?.Employees.Find(employee => employee.Id == employeeId);
    }
}
