using Modiva;

// Reads MODIVA_API_KEY from the environment (or pass new ModivaOptions { ApiKey = "..." }).
using var modiva = new ModivaClient();

// Pick the first connected account.
var connections = await modiva.Connections.ListAsync();
if (connections.Count == 0)
{
    Console.Error.WriteLine("No connected accounts. Create one with Connections.CreateUrlAsync(...).");
    return;
}

var connection = connections[0];
Console.WriteLine($"Posting through {connection.IntegrationSlug} ({connection.Id})");

var post = await modiva.Social.Posts.CreateAsync(new CreatePostParams
{
    ConnectionId = connection.Id,
    Text = "Hello from the Modiva .NET SDK!",
});

Console.WriteLine($"Created post {post.Id} — status: {post.Status}");
if (post.Permalink is not null)
    Console.WriteLine($"Permalink: {post.Permalink}");
