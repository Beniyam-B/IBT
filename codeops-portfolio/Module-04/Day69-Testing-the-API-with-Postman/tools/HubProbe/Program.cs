using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;

// A test client for the order hub. Modes: unauth, watch, gap. Output lines are read by the test script.
const string Api = "http://localhost:5217";

var mode = args.Length > 0 ? args[0] : "";
string Arg(string name, string fallback = "")
{
    var i = Array.IndexOf(args, "--" + name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
}
bool Flag(string name) => Array.IndexOf(args, "--" + name) >= 0;

var label = Arg("label", mode);
void Say(string text) => Console.WriteLine($"[{label}] {text}");

var token = Arg("token");
var orderId = int.Parse(Arg("order", "0"));
var seconds = int.Parse(Arg("seconds", "10"));
var rejoin = Flag("rejoin");

HubConnection Build(string? tok) => new HubConnectionBuilder()
    .WithUrl($"{Api}/hubs/orders", o => { if (tok is not null) o.AccessTokenProvider = () => Task.FromResult<string?>(tok); })
    .WithAutomaticReconnect(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10) })
    .Build();

HttpClient Http(string tok)
{
    var h = new HttpClient { BaseAddress = new Uri(Api) };
    h.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tok);
    return h;
}

async Task<string> StatusAsync(HttpClient h)
{
    var r = await h.GetAsync($"/api/v1/orders/{orderId}");
    if (!r.IsSuccessStatusCode) return $"HTTP {(int)r.StatusCode}";
    var j = await r.Content.ReadFromJsonAsync<JsonElement>();
    return j.GetProperty("status").GetString() ?? "?";
}

async Task WatchAsync(HubConnection hub)
{
    try { await hub.InvokeAsync("Watch", orderId); Say("WATCH ok"); }
    catch (Exception ex) { Say("WATCH refused: " + ex.Message); }
}

if (mode == "unauth")
{
    var anonymous = Build(null);
    try { await anonymous.StartAsync(); Say("CONNECTED (this should not happen)"); }
    catch (Exception ex) { Say("REFUSED " + ex.GetType().Name + ": " + ex.Message); }
    return;
}

if (mode == "watch")
{
    var http = Http(token);
    var hub = Build(token);
    hub.On<JsonElement>("OrderStatusChanged", p => Say("EVENT " + p.GetRawText()));
    hub.Reconnecting += _ => { Say("RECONNECTING"); return Task.CompletedTask; };
    hub.Reconnected += async _ =>
    {
        Say("RECONNECTED");
        if (rejoin)
        {
            await WatchAsync(hub);                                   // a reconnection is a new connection with no groups
            Say("REFETCH status=" + await StatusAsync(http));       // and anything missed in between is fetched over HTTP
        }
    };
    hub.Closed += _ => { Say("CLOSED"); return Task.CompletedTask; };

    await hub.StartAsync();
    Say("CONNECTED");
    await WatchAsync(hub);
    await Task.Delay(TimeSpan.FromSeconds(seconds));
    await hub.StopAsync();
    Say("DONE");
    return;
}

if (mode == "gap")
{
    // The client goes offline, the order changes while it is away, then it comes back and re-joins.
    var http = Http(token);
    var restaurant = Http(Arg("rtoken"));
    var events = 0;
    var hub = Build(token);
    hub.On<JsonElement>("OrderStatusChanged", p => { events++; Say("EVENT " + p.GetRawText()); });

    await hub.StartAsync();
    await WatchAsync(hub);
    await hub.StopAsync();
    Say("OFFLINE");

    var next = Arg("status", "Preparing");
    var req = new HttpRequestMessage(HttpMethod.Patch, $"/api/v1/orders/{orderId}/status") { Content = JsonContent.Create(new { status = next }) };
    var patched = await restaurant.SendAsync(req);
    Say($"WHILE OFFLINE the restaurant moved the order to {next} (HTTP {(int)patched.StatusCode})");

    await hub.StartAsync();
    await WatchAsync(hub);
    Say("BACK ONLINE and re-joined");
    await Task.Delay(2000);
    Say($"EVENTS RECEIVED after coming back: {events}");
    Say("HTTP REFETCH status=" + await StatusAsync(http));
    await hub.StopAsync();
    Say("DONE");
    return;
}

Say("unknown mode");