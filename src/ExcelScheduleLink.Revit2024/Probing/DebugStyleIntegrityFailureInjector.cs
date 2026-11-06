using System;

namespace ExcelScheduleLink.Revit2024.Probing
{
    /// <summary>
    /// Probe-manifest-only one-shot hooks for a post-render style-validation
    /// failure and a rolled-back scan reported as Affected. The first is
    /// consumed by the renderer's validation guard; the second is consumed by
    /// the rolled-back scanner. The type is present in Release because probe
    /// commands share the product DLL, but production code never arms either
    /// hook; the production manifest and ribbon expose no command that can arm
    /// them.
    /// </summary>
    internal static class DebugStyleIntegrityFailureInjector
    {
        private static bool _failNext;
        // Negative while disarmed; otherwise the number of rolled-back scans
        // still allowed to pass before one is reported as Affected.
        private static int _affectedScansToPass = -1;

        public static void ArmNextValidationFailure()
        {
            _failNext = true;
        }

        public static bool ConsumeNextValidationFailure()
        {
            if (!_failNext)
            {
                return false;
            }
            _failNext = false;
            return true;
        }

        public static void ArmAffectedScan(int scansToPass)
        {
            if (scansToPass < 0)
            {
                throw new ArgumentOutOfRangeException("scansToPass");
            }
            _affectedScansToPass = scansToPass;
        }

        public static bool ConsumeAffectedScan()
        {
            if (_affectedScansToPass < 0)
            {
                return false;
            }
            if (_affectedScansToPass > 0)
            {
                _affectedScansToPass--;
                return false;
            }
            _affectedScansToPass = -1;
            return true;
        }
    }
}
