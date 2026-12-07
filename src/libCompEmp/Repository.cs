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
        var rosters = new Dictionary<Company, List<Employee>>(ReferenceEqualityComparer.Instance);
        var members = new HashSet<Employee>(ReferenceEqualityComparer.Instance);
        foreach (var company in companieslist)
        {
            ArgumentNullException.ThrowIfNull(company);
            company.State.CheckOwner(Context);
            if (company.Id <= 0)
                throw new ArgumentException("ID компании должен быть положительным.", nameof(companieslist));
            if (!companyIds.Add(company.Id))
                throw new ArgumentException($"Повторяется ID компании: {company.Id}.", nameof(companieslist));

            CheckEmployees(company.Employees, members);
            // Старая и новая компании могут ссылаться на один список.
            rosters.Add(company, company.Employees.ToList());
        }

        foreach (var old in Context.Companies)
        {
            ClearRoster(old, members);
            if (!rosters.ContainsKey(old))
                old.State.Detach();
        }
        Context.Companies.Clear();
        foreach (var company in companieslist)
        {
            company.State.AttachTo(Context);
            company.Employees = rosters[company];
            foreach (var employee in company.Employees)
                AttachEmployee(employee, company);
            Context.Companies.Add(company);
        }

        return Context.Companies.Count;
    }

    public Company? UpdateCompany(Company company)
    {
        ArgumentNullException.ThrowIfNull(company);
        var stored = FindCompany(company);
        if (stored != null)
            stored.Name = company.Name;

        return stored;
    }

    public void RemoveCompany(Company company)
    {
        var stored = FindCompany(company);
        if (stored == null)
            return;

        ClearRoster(stored);
        stored.State.Detach();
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

    internal Company? FindCompany(Company? company)
    {
        if (company == null)
            return null;

        var stored = GetCompany(company.Id);
        if (stored == null)
            return null;

        stored.State.AttachTo(Context);
        return company.State.Matches(stored.State) ? stored : null;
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
        var members = new HashSet<Employee>(ReferenceEqualityComparer.Instance);
        CheckEmployees(emplist, members);
        var stored = FindCompany(company);
        if (stored == null)
            return 0;

        // На вход может прийти тот же список, который предстоит очистить.
        var replacement = emplist.ToList();
        ClearRoster(stored, members);
        foreach (var employee in replacement)
        {
            if (employee.Company?.State.Owner == Context && employee.Company != stored)
                employee.Company.Employees.Remove(employee);

            AttachEmployee(employee, stored);
            stored.Employees.Add(employee);
        }

        return stored.Employees.Count;
    }

    private void CheckEmployees(List<Employee> employees, HashSet<Employee> members)
    {
        ArgumentNullException.ThrowIfNull(employees);
        var employeeIds = new HashSet<int>();
        foreach (var employee in employees)
        {
            ArgumentNullException.ThrowIfNull(employee);
            employee.State.CheckOwner(Context);
            if (employee.Company != null)
                employee.Company.State.CheckOwner(Context);
            if (employee.Id <= 0)
                throw new ArgumentException("ID сотрудника должен быть положительным.", nameof(employees));
            if (!employeeIds.Add(employee.Id))
                throw new ArgumentException($"Повторяется ID сотрудника: {employee.Id}.", nameof(employees));
            if (!members.Add(employee))
                throw new ArgumentException("Один сотрудник указан в двух компаниях.", nameof(employees));
        }
    }

    private static void ClearRoster(Company company, HashSet<Employee>? retained = null)
    {
        foreach (var employee in company.Employees)
        {
            employee.Company = null;
            if (retained == null || !retained.Contains(employee))
                employee.State.Detach();
        }
        company.Employees.Clear();
    }

    private void AttachEmployee(Employee employee, Company company)
    {
        employee.State.AttachTo(Context);
        employee.Company = company;
        employee.CompanyId = company.Id;
    }

    public Employee? UpdateEmployee(Employee employee, Company company)
    {
        ArgumentNullException.ThrowIfNull(employee);
        ArgumentNullException.ThrowIfNull(company);
        var stored = FindEmployee(employee, FindCompany(company));
        if (stored != null)
            stored.Name = employee.Name;

        return stored;
    }

    public void RemoveEmployee(Employee employee, Company company)
    {
        var owner = FindCompany(company);
        if (owner == null)
            return;

        var stored = FindEmployee(employee, owner);
        if (stored == null)
            return;

        owner.Employees.Remove(stored);
        stored.Company = null;
        stored.State.Detach();
    }

    private Employee? FindEmployee(Employee? employee, Company? owner)
    {
        if (employee == null || owner == null || employee.CompanyId != owner.Id)
            return null;
        if (employee.Company != null && FindCompany(employee.Company) != owner)
            return null;

        var stored = owner.Employees.Find(item => item.Id == employee.Id);
        if (stored == null)
            return null;

        stored.State.AttachTo(Context);
        return employee.State.Matches(stored.State) ? stored : null;
    }

    public IEnumerable<Employee> GetEmployees(Company company)
    {
        var stored = FindCompany(company);
        return stored?.Employees.ToList() ?? new List<Employee>();
    }

    public Employee? GetEmployee(int employeeId, int companyId)
    {
        if (employeeId <= 0)
            return null;

        return GetCompany(companyId)?.Employees.Find(employee => employee.Id == employeeId);
    }
}
