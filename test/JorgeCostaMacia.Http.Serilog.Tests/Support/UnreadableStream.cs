namespace JorgeCostaMacia.Http.Serilog.Tests.Support;

/// <summary>
/// A request body that seeks but fails when read, as a connection that drops mid-request does: it drives the
/// branch where the enrichment cannot read the body.
/// </summary>
internal sealed class UnreadableStream : MemoryStream
{
    public UnreadableStream(byte[] buffer) : base(buffer) { }

    public override int Read(byte[] buffer, int offset, int count)
        => throw new IOException("The connection dropped.");

    public override int Read(Span<byte> buffer)
        => throw new IOException("The connection dropped.");

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        => throw new IOException("The connection dropped.");

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        => throw new IOException("The connection dropped.");
}
