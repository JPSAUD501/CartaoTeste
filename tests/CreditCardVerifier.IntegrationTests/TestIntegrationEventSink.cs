using CreditCardVerifier.Application.Contracts;

namespace CreditCardVerifier.IntegrationTests;

public sealed class TestIntegrationEventSink
{
    private readonly List<CardRegisteredIntegrationEvent> _messages = [];
    private readonly object _syncRoot = new();

    public IReadOnlyCollection<CardRegisteredIntegrationEvent> Messages
    {
        get
        {
            lock (_syncRoot)
            {
                return _messages.ToArray();
            }
        }
    }

    public void Add(CardRegisteredIntegrationEvent message)
    {
        lock (_syncRoot)
        {
            _messages.Add(message);
        }
    }

    public void Clear()
    {
        lock (_syncRoot)
        {
            _messages.Clear();
        }
    }
}
