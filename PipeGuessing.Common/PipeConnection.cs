using System.Text.Json;

namespace PipeGuessing.Common;

public sealed class PipeConnection : IDisposable
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly Stream _stream;

    public PipeConnection(Stream stream)
    {
        _stream = stream;
    }

    public async Task SendAsync(PipeEnvelope message, CancellationToken cancellationToken = default)
    {
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(message, SerializerOptions);
        byte[] lengthBuffer = BitConverter.GetBytes(payload.Length);

        await _stream.WriteAsync(lengthBuffer, cancellationToken);
        await _stream.WriteAsync(payload, cancellationToken);
        await _stream.FlushAsync(cancellationToken);
    }

    public async Task<PipeEnvelope> ReceiveAsync(CancellationToken cancellationToken = default)
    {
        byte[] lengthBuffer = new byte[sizeof(int)];
        await ReadExactlyAsync(lengthBuffer, cancellationToken);

        int payloadLength = BitConverter.ToInt32(lengthBuffer);

        if (payloadLength <= 0)
        {
            throw new InvalidDataException("The pipe message length is invalid.");
        }

        byte[] payload = new byte[payloadLength];
        await ReadExactlyAsync(payload, cancellationToken);

        PipeEnvelope? envelope = JsonSerializer.Deserialize<PipeEnvelope>(payload, SerializerOptions);

        if (envelope is null)
        {
            throw new InvalidDataException("The pipe message could not be deserialized.");
        }

        return envelope;
    }

    public void Dispose()
    {
        _stream.Dispose();
    }

    private async Task ReadExactlyAsync(byte[] buffer, CancellationToken cancellationToken)
    {
        int offset = 0;

        while (offset < buffer.Length)
        {
            int bytesRead = await _stream.ReadAsync(buffer.AsMemory(offset), cancellationToken);

            if (bytesRead == 0)
            {
                throw new EndOfStreamException("The pipe closed before the full message was received.");
            }

            offset += bytesRead;
        }
    }
}
