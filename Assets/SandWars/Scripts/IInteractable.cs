/// <summary>Объект, с которым можно взаимодействовать по E.</summary>
internal interface IInteractable
{
    public void Interact();
}

/// <summary>Объект, который умеет закрывать себя сам (панель по Escape).</summary>
internal interface ICloseable
{
    /// <summary>Открыт ли объект сейчас.</summary>
    bool IsOpen { get; }

    /// <summary>Закрывает объект; если уже закрыт — ничего не делает.</summary>
    void Close();
}
