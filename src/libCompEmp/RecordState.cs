namespace libCompEmp;

internal sealed class RecordState
{
    private object? _key;
    internal ApplicationContext? Owner { get; private set; }

    internal void CheckOwner(ApplicationContext context)
    {
        if (Owner != null && Owner != context)
            throw new ArgumentException("Запись принадлежит другому контексту.");
    }

    internal void AttachTo(ApplicationContext context)
    {
        if (Owner == context)
            return;
        CheckOwner(context);

        Owner = context;
        _key = new object();
    }

    internal void Detach()
    {
        // Старая ссылка помнит запись, даже если её номер выдадут снова.
        _key ??= new object();
        Owner = null;
    }

    internal bool Matches(RecordState stored)
    {
        // Отдельный объект с изменениями связывается с записью при первом поиске.
        _key ??= stored._key;
        return _key == stored._key;
    }
}
