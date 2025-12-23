// <copyright file="Chat.cs" company="Ilya Krivtsov">
// Copyright (c) Ilya Krivtsov. All rights reserved.
// </copyright>

namespace ConsoleChat;

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

/// <summary>
/// Network chat.
/// </summary>
public class Chat
{
    private static readonly string ExitMessage = "exit";

    private readonly ChatMode mode;
    private readonly IPEndPoint endPoint;
    private readonly Func<string> readMessageCallback;
    private readonly Action<string> writeMessageCallback;
    private readonly Action<string> errorCallback;

    private readonly TcpListener? listener;
    private readonly TcpClient? client;
    private readonly ConcurrentQueue<string> messageQ = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="Chat"/> class.
    /// </summary>
    /// <param name="mode">Chat mode.</param>
    /// <param name="endPoint">Endpoint to use.</param>
    /// <param name="readMessageCallback">Callback that is called to read message to send.</param>
    /// <param name="writeMessageCallback">Callback that is called on received message.</param>
    /// <param name="errorCallback">Callback that is called when an error occurs.</param>
    public Chat(ChatMode mode, IPEndPoint endPoint, Func<string> readMessageCallback, Action<string> writeMessageCallback, Action<string> errorCallback)
    {
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentException("Invalid mode", nameof(mode));
        }

        this.mode = mode;
        this.endPoint = endPoint;
        this.readMessageCallback = readMessageCallback;
        this.writeMessageCallback = writeMessageCallback;
        this.errorCallback = errorCallback;
        if (mode == ChatMode.Server)
        {
            listener = new(endPoint);
        }
        else
        {
            client = new();
        }
    }

    /// <summary>
    /// Connects and exchanges messages until connection is closed.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Task representing this method.</returns>
    public async Task ConnectAndExchange(CancellationToken ct)
    {
        if (mode == ChatMode.Server)
        {
            await Listen(ct);
        }
        else
        {
            await Connect(ct);
        }
    }

    private async Task Listen(CancellationToken ct)
    {
        Debug.Assert(listener != null, "listener should be initialized");

        listener.Start();

        Socket socket;
        try
        {
            socket = await listener.AcceptSocketAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        var stream = new NetworkStream(socket);
        Task receiveTask = ReceiveMessages(stream, ct);
        Task sendTask = SendMessages(stream, ct);
        await Task.WhenAny(receiveTask, sendTask);

        socket.Close();
    }

    private async Task Connect(CancellationToken ct)
    {
        Debug.Assert(client != null, "listener should be initialized");

        await client.ConnectAsync(endPoint);

        var stream = client.GetStream();
        Task receiveTask = Task.Run(async () => ReceiveMessages(stream, ct));
        Task sendTask = Task.Run(async () => SendMessages(stream, ct));
        await Task.WhenAny(receiveTask, sendTask);

        client.Close();
    }

    private async Task ReceiveMessages(Stream stream, CancellationToken ct)
    {
        var reader = new StreamReader(stream);
        while (!ct.IsCancellationRequested)
        {
            var message = await reader.ReadLineAsync(ct);
            if (message == null)
            {
                break;
            }

            writeMessageCallback(message);
            if (message == ExitMessage)
            {
                break;
            }
        }
    }

    private async Task SendMessages(Stream stream, CancellationToken ct)
    {
        var writer = new StreamWriter(stream);
        while (!ct.IsCancellationRequested)
        {
            var message = readMessageCallback();

            await writer.WriteLineAsync(message);
            if (message == ExitMessage)
            {
                break;
            }
        }
    }
}
