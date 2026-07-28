namespace SonicEdge.Gaming.Services;

/// <summary>Disables the Phone service used by Phone Link. Skip if you use Phone Link with your phone.</summary>
public class PhoneServiceTweak : ServiceDisableTweak
{
    protected override string ServiceName => "PhoneSvc";
    protected override int DefaultStartMode => 3; // Manual on stock Windows

    public override string Id => "phone-service";
    public override string Name => "Disable Phone Link service (PhoneSvc)";
    public override string Description => "Stops the phone-pairing service. Trade-off: Phone Link (calls/texts from your PC) stops working while disabled.";
}
