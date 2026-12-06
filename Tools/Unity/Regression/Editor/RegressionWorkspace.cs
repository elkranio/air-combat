using System;
using System.IO;
using UnityEngine;

namespace AirCombat
{
    internal static class RegressionWorkspace
    {
        internal static string RequireOutputDirectory()
        {
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string output = Environment.GetEnvironmentVariable("TRIDENT_REGRESSION_OUTPUT");
            string expected = Path.GetFullPath(Path.Combine(project, "..", "results"));
            if (!File.Exists(Path.Combine(project, ".arch01-regression-project")) ||
                string.IsNullOrEmpty(output) || !Directory.Exists(output) ||
                !string.Equals(Path.GetFullPath(output), expected, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Run the ARCH01 checks in a disposable project via run.sh.");
            return expected;
        }
    }
}
