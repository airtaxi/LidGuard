using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using LidGuard.Power;
using LidGuard.Results;
using LidGuard.Services;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Power;
using Windows.Win32.System.Registry;

namespace LidGuard.Power;

[SupportedOSPlatform("windows6.1")]
public sealed class LidActionService : ILidActionService
{
    private static readonly Guid s_systemButtonSubgroupIdentifier = new("4f971e89-eebd-4455-a8de-9e59040e7347");
    private static readonly Guid s_lidActionSettingIdentifier = new("5ca83367-6e45-459f-a27b-476b1d01c936");

    public unsafe LidGuardOperationResult<Guid> GetActivePowerSchemeIdentifier()
    {
        var nativeError = PInvoke.PowerGetActiveScheme(null, out var activePowerSchemePointer);
        if (!Succeeded(nativeError)) return LidGuardOperationResult<Guid>.Failure("Failed to read the active Windows power scheme.", (int)(uint)nativeError);

        try { return LidGuardOperationResult<Guid>.Success(*activePowerSchemePointer); }
        finally { PInvoke.LocalFree((HLOCAL)(nint)activePowerSchemePointer); }
    }

    public unsafe LidGuardOperationResult<bool> PowerSchemeExists(Guid powerSchemeIdentifier)
    {
        for (var index = 0u; ; index++)
        {
            Guid enumeratedPowerSchemeIdentifier;
            var bufferSize = (uint)sizeof(Guid);
            var nativeError = PInvoke.PowerEnumerate(default(HKEY), null, null, POWER_DATA_ACCESSOR.ACCESS_SCHEME, index, (byte*)&enumeratedPowerSchemeIdentifier, &bufferSize);
            if (nativeError == WIN32_ERROR.ERROR_NO_MORE_ITEMS) return LidGuardOperationResult<bool>.Success(false);
            if (!Succeeded(nativeError)) return LidGuardOperationResult<bool>.Failure("Failed to enumerate the Windows power schemes.", (int)(uint)nativeError);
            if (enumeratedPowerSchemeIdentifier == powerSchemeIdentifier) return LidGuardOperationResult<bool>.Success(true);
        }
    }

    public LidGuardOperationResult<PowerLine> GetCurrentPowerLine()
    {
        if (!PInvoke.GetSystemPowerStatus(out var systemPowerStatus)) return LidGuardOperationResult<PowerLine>.Failure("Failed to read the Windows power connection state.", Marshal.GetLastPInvokeError());

        return systemPowerStatus.ACLineStatus switch
        {
            0 => LidGuardOperationResult<PowerLine>.Success(PowerLine.DirectCurrent),
            1 or 2 => LidGuardOperationResult<PowerLine>.Success(PowerLine.AlternatingCurrent),
            _ => LidGuardOperationResult<PowerLine>.Failure($"The Windows power connection state is unknown (AC line status: {systemPowerStatus.ACLineStatus}).")
        };
    }

    public LidGuardOperationResult<LidAction> ReadLidAction(Guid powerSchemeIdentifier, PowerLine powerLine)
    {
        var nativeErrorCode = powerLine == PowerLine.AlternatingCurrent ? ReadAlternatingCurrentLidAction(powerSchemeIdentifier, out var value) : ReadDirectCurrentLidAction(powerSchemeIdentifier, out value);

        if (nativeErrorCode != 0) return LidGuardOperationResult<LidAction>.Failure("Failed to read the Windows lid close action.", (int)nativeErrorCode);
        return LidGuardOperationResult<LidAction>.Success((LidAction)value);
    }

    public LidGuardOperationResult WriteLidAction(Guid powerSchemeIdentifier, PowerLine powerLine, LidAction lidAction)
    {
        var nativeErrorCode = powerLine == PowerLine.AlternatingCurrent ? WriteAlternatingCurrentLidAction(powerSchemeIdentifier, lidAction) : WriteDirectCurrentLidAction(powerSchemeIdentifier, lidAction);

        if (nativeErrorCode != 0) return LidGuardOperationResult.Failure("Failed to write the Windows lid close action.", (int)nativeErrorCode);
        return LidGuardOperationResult.Success();
    }

    public LidGuardOperationResult ApplyPowerScheme(Guid powerSchemeIdentifier)
    {
        var nativeError = PInvoke.PowerSetActiveScheme(null, powerSchemeIdentifier);
        if (!Succeeded(nativeError)) return LidGuardOperationResult.Failure("Failed to apply the Windows power scheme.", (int)(uint)nativeError);
        return LidGuardOperationResult.Success();
    }

    private static unsafe uint ReadAlternatingCurrentLidAction(Guid powerSchemeIdentifier, out uint value)
    {
        var nativeError = PInvoke.PowerReadACValueIndex(null, powerSchemeIdentifier, s_systemButtonSubgroupIdentifier, s_lidActionSettingIdentifier, out value);
        return (uint)nativeError;
    }

    private static unsafe uint ReadDirectCurrentLidAction(Guid powerSchemeIdentifier, out uint value) => PInvoke.PowerReadDCValueIndex(null, powerSchemeIdentifier, s_systemButtonSubgroupIdentifier, s_lidActionSettingIdentifier, out value);

    private static unsafe uint WriteAlternatingCurrentLidAction(Guid powerSchemeIdentifier, LidAction lidAction)
    {
        var nativeError = PInvoke.PowerWriteACValueIndex(null, powerSchemeIdentifier, s_systemButtonSubgroupIdentifier, s_lidActionSettingIdentifier, (uint)lidAction);
        return (uint)nativeError;
    }

    private static unsafe uint WriteDirectCurrentLidAction(Guid powerSchemeIdentifier, LidAction lidAction) => PInvoke.PowerWriteDCValueIndex(null, powerSchemeIdentifier, s_systemButtonSubgroupIdentifier, s_lidActionSettingIdentifier, (uint)lidAction);

    private static bool Succeeded(WIN32_ERROR nativeError) => (uint)nativeError == 0;
}
