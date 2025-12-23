// <copyright file="Program.cs" company="Ilya Krivtsov">
// Copyright (c) Ilya Krivtsov. All rights reserved.
// </copyright>

using System.Net;
using System.Net.Sockets;

using ConsoleChat;

if (args.Length == 0)
{
    Console.WriteLine("""
    Console chat
    Usage:
        server mode:
        dotnet run -- [port]

        client mode:
        dotnet run -- [ip] [port]

        type 'exit' to exit, closes all connections
    """);
    return 0;
}

var mode = args.Length == 1 ? ChatMode.Server : ChatMode.Client;

IPAddress ip;
string rawPort;
if (mode == ChatMode.Client)
{
    var rawIp = args[0];
    if (!IPAddress.TryParse(rawIp, out var parsedIp) || parsedIp == null)
    {
        Console.Error.WriteLine("error: incorrect ip format");
        return 1;
    }

    ip = parsedIp;
    rawPort = args[1];
}
else
{
    ip = IPAddress.Parse("127.0.0.1");
    rawPort = args[0];
}

if (!int.TryParse(rawPort, out int port))
{
    Console.Error.WriteLine("error: incorrect port format");
    return 1;
}

var endpoint = new IPEndPoint(ip, port);
Console.WriteLine($"{(mode == ChatMode.Server ? "Listening on" : "Connection to")} {endpoint}");

string ReadMessage()
{
    return Console.ReadLine() ?? string.Empty;
}

void WriteMessage(string message)
{
    Console.Write("> ");
    Console.WriteLine(message);
}

void WriteError(string error)
{
    Console.Write("! ");
    Console.WriteLine(error);
}

var chat = new Chat(mode, endpoint, ReadMessage, WriteMessage, WriteError);

var cts = new CancellationTokenSource();

Console.CancelKeyPress += (o, e) =>
{
    e.Cancel = false;
    cts.Cancel();
};

await chat.ConnectAndExchange(cts.Token);

Console.WriteLine("Disconnected");

return 0;
