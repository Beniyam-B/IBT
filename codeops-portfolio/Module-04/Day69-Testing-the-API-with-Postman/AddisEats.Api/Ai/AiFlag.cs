namespace AddisEats.Api.Ai;

using Microsoft.Extensions.Options;

// The switches. They follow configuration until someone flips them at runtime (an incident does not wait for a redeploy).
public class AiFlag(IOptionsMonitor<AiOptions> options)
{
    private int _enabled = -1, _fake = -1;   // -1 = follow configuration

    public bool Enabled => Volatile.Read(ref _enabled) switch { < 0 => options.CurrentValue.Enabled, var v => v == 1 };
    public bool UseFake => Volatile.Read(ref _fake) switch { < 0 => options.CurrentValue.UseFake, var v => v == 1 };

    public void SetEnabled(bool value) => Volatile.Write(ref _enabled, value ? 1 : 0);
    public void SetFake(bool value) => Volatile.Write(ref _fake, value ? 1 : 0);
}