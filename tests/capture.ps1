# Screenshot helper for the tests. Captures only the given process's own window with PrintWindow,
# so nothing else on the screen ends up in the picture. Dot-source it.
Add-Type -AssemblyName System.Drawing
if (-not ('Lo364Shot' -as [type])) {
Add-Type @'
using System; using System.Collections.Generic; using System.Runtime.InteropServices;
public static class Lo364Shot {
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    public static List<IntPtr> Windows(uint[] pids) {
        var list = new List<IntPtr>();
        EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
            if (Array.IndexOf(pids, p) >= 0 && IsWindowVisible(h)) list.Add(h); return true; }, IntPtr.Zero);
        return list;
    }
}
'@
}

# Saves a PNG of a window of the processes: the largest one, or the smallest above 100x60 with -Smallest (dialogs).
function Save-WindowShot([int[]]$ProcessIds, [string]$Path, [switch]$Smallest) {
    $wins = foreach ($h in [Lo364Shot]::Windows([uint32[]]$ProcessIds)) {
        $r = New-Object Lo364Shot+RECT; [void][Lo364Shot]::GetWindowRect($h, [ref]$r)
        $w = $r.R - $r.L; $ht = $r.B - $r.T
        if ($w -gt 100 -and $ht -gt 60) { [pscustomobject]@{ H = $h; W = $w; Ht = $ht; A = $w * $ht } }
    }
    $pick = if ($Smallest) { $wins | Sort-Object A | Select-Object -First 1 } else { $wins | Sort-Object A -Descending | Select-Object -First 1 }
    if (-not $pick) { return $false }
    $bmp = New-Object Drawing.Bitmap $pick.W, $pick.Ht
    $g = [Drawing.Graphics]::FromImage($bmp); $dc = $g.GetHdc()
    [void][Lo364Shot]::PrintWindow($pick.H, $dc, 2)
    $g.ReleaseHdc($dc); $g.Dispose()
    New-Item -ItemType Directory -Force (Split-Path $Path) | Out-Null
    $bmp.Save($Path, [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
    $true
}
