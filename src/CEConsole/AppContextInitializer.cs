using libCompEmp;

namespace CEConsole;

internal static class AppContextInitializer
{
    public static Repository CreateRepository()
    {
        var context = new ApplicationContext();
        var repository = new Repository(context);
        var factory = new CEFactory(repository);
        repository.FactoryRegistration(factory);
        return repository;
    }
}
