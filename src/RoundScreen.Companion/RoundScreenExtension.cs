using Microsoft.CommandPalette.Extensions;
using System.Runtime.InteropServices;
using System.Threading;

namespace RoundScreen.Companion;

[Guid("A8CA9101-BAF7-4DB9-A738-19DA223B3541")]
public sealed partial class RoundScreenExtension : IExtension, IDisposable
{
    private readonly ManualResetEvent _disposedEvent;
    private readonly RoundScreenCommandsProvider _provider = new();

    public RoundScreenExtension(ManualResetEvent disposedEvent) => _disposedEvent = disposedEvent;

    public object? GetProvider(ProviderType providerType) =>
        providerType == ProviderType.Commands ? _provider : null;

    public void Dispose() => _disposedEvent.Set();
}
