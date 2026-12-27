namespace DigimonWorld.Frontend.Web.Services;

/// <summary>Sends a message to the maker, with the server code in functions/api/contact.js. That does not run with "dotnet run".</summary>
public static class ContactService
{
    /// <summary>Program.cs gives the one with the address of the site, the tests one that sends nothing.</summary>
    internal static HttpClient Client { get; set; } = new();

    public static async Task<bool> SendAsync(string name, string email, string message, string check)
    {
        using FormUrlEncodedContent content = new(new Dictionary<string, string>
        {
            ["name"] = name,
            ["email"] = email,
            ["message"] = message,
            ["check"] = check
        });

        try
        {
            using HttpResponseMessage response = await Client.PostAsync("api/contact", content);

            return response.IsSuccessStatusCode;
        } catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }
}