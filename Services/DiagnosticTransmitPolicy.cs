using System;
using System.Linq;

namespace J2534Diag
{
    /// <summary>
    /// Fail-closed application-level safety boundary: capture-only CAN
    /// connections must not send diagnostic payloads. This does not control
    /// electrical CAN acknowledgements from the J2534 adapter.
    /// </summary>
    public static class DiagnosticTransmitPolicy
    {
        // Byte-level gate for the existing engine paths. This is not an OEM
        // applicability claim for legacy 29-bit operation. New module requests
        // cannot pass this general entry point.
        public static void RequireReviewedLegacyFrame(byte[] frame)
        {
            if (frame == null || frame.Length != 12)
                throw new InvalidOperationException("Unreviewed diagnostic frame length.");
            uint id = ((uint)frame[0] << 24) | ((uint)frame[1] << 16) |
                ((uint)frame[2] << 8) | frame[3];
            bool engine = id == 0x7DF || id == 0x7E0 || id == 0x18DB33F1;
            bool directed = id >= 0x7E0 && id <= 0x7E7 ||
                (id & 0xFFFF00FFu) == 0x18DA00F1u;
            bool padded = frame.Skip(7).All(b => b == 0);
            bool pid = frame[6] == 0x0C || frame[6] == 0x06 || frame[6] == 0x07 ||
                frame[6] == 0x08 || frame[6] == 0x09 || frame[6] == 0x11;
            bool monitor = (frame[6] & 31) == 0 || frame[6] >= 0xA2 && frame[6] <= 0xA9;
            if (engine && frame[4] == 2 && frame[5] == 1 && pid && padded) return;
            if ((engine || directed) && frame[4] == 2 && frame[5] == 6 && monitor && padded) return;
            if (id == 0x7E0 && frame[4] == 2 && frame[5] == 9 && frame[6] == 2 && padded) return;
            if (engine && frame[4] == 3 && frame[5] == 0x22 && frame[6] == 0xF1 &&
                frame[7] == 0x90 && frame.Skip(8).All(b => b == 0)) return;
            // Existing VIN/Mode06 callers separately require a matching pending
            // first frame before requesting CTS. No new module FC is admitted.
            if (directed && frame[4] == 0x30 && frame.Skip(5).All(b => b == 0)) return;
            throw new InvalidOperationException("Diagnostic request is outside the reviewed engine allowlist.");
        }

        public static void RequireActiveDiagnostics(bool captureOnlyMode)
        {
            if (captureOnlyMode)
                throw new InvalidOperationException(
                    "Diagnostic transmission is disabled in capture-only mode.");
        }
    }
}
