// <copyright file="ChatMode.cs" company="Ilya Krivtsov">
// Copyright (c) Ilya Krivtsov. All rights reserved.
// </copyright>

namespace ConsoleChat;

/// <summary>
/// Mode that is used for the chat.
/// </summary>
public enum ChatMode
{
    /// <summary>
    /// Listen for connection.
    /// </summary>
    Server,

    /// <summary>
    /// Connect to server.
    /// </summary>
    Client,
}
