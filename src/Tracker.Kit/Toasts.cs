namespace Tracker.Kit;

/// <summary>Short-lived messages shown at the bottom of the screen.</summary>
public sealed class Toasts
{
    public event Action? Changed;
    public List<(Guid Id, string Text, bool Error)> Items { get; } = [];

    public void Show(string text, bool error = false)
    {
        var id = Guid.NewGuid();
        Items.Add((id, text, error));
        Changed?.Invoke();
        _ = Task.Delay(error ? 8000 : 4500).ContinueWith(_ =>
        {
            Items.RemoveAll(i => i.Id == id);
            Changed?.Invoke();
        });
    }
}
