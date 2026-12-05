using System.ComponentModel;

namespace Bloxstrap.Fullstrap
{
    public static class FpsPermission
    {
        public static string BuildScript(string user) =>
            "try { Add-LocalGroupMember -SID 'S-1-5-32-559' -Member '" + user.Replace("'", "''") + "' -ErrorAction Stop } " +
            "catch { if ($_.FullyQualifiedErrorId -notlike 'MemberExists*') { exit 1 } }";

        public static bool Grant()
        {
            string user = $"{Environment.UserDomainName}\\{Environment.UserName}";
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(BuildScript(user)));

            try
            {
                using var process = Process.Start(new ProcessStartInfo
                {
                    FileName = Path.Combine(Paths.System, "WindowsPowerShell", "v1.0", "powershell.exe"),
                    Arguments = $"-NoProfile -EncodedCommand {encoded}",
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden
                })!;

                process.WaitForExit();

                return process.ExitCode == 0;
            }
            catch (Win32Exception ex)
            {
                App.Logger.WriteException("FpsPermission::Grant", ex);
                return false;
            }
        }
    }
}
