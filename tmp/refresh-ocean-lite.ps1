Add-Type -TypeDefinition @'
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class OceanLiteNative {
    [DllImport("user32.dll")] public static extern IntPtr GetMenu(IntPtr window);
    [DllImport("user32.dll")] public static extern int GetMenuItemCount(IntPtr menu);
    [DllImport("user32.dll")] public static extern IntPtr GetSubMenu(IntPtr menu, int index);
    [DllImport("user32.dll")] public static extern uint GetMenuItemID(IntPtr menu, int index);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetMenuString(IntPtr menu, uint index, StringBuilder value, int count, uint flags);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
}
'@
$taskUnity = Get-Process Unity | Where-Object { $_.MainWindowTitle -like 'FarmSimulator_HyperCasual -*' } | Select-Object -First 1
if ($null -eq $taskUnity) { throw 'Project Unity window not found.' }
$taskMenu = [OceanLiteNative]::GetMenu($taskUnity.MainWindowHandle)
$taskRefreshId = $null
for ($taskPos=0; $taskPos -lt [OceanLiteNative]::GetMenuItemCount($taskMenu); $taskPos++) {
    $taskLabel = New-Object System.Text.StringBuilder 256
    $null = [OceanLiteNative]::GetMenuString($taskMenu, [uint32]$taskPos, $taskLabel, 256, 1024)
    if ($taskLabel.ToString() -notlike '*Assets*') { continue }
    $taskAssetMenu = [OceanLiteNative]::GetSubMenu($taskMenu, $taskPos)
    for ($taskItem=0; $taskItem -lt [OceanLiteNative]::GetMenuItemCount($taskAssetMenu); $taskItem++) {
        $taskItemLabel = New-Object System.Text.StringBuilder 256
        $null = [OceanLiteNative]::GetMenuString($taskAssetMenu, [uint32]$taskItem, $taskItemLabel, 256, 1024)
        if ($taskItemLabel.ToString() -like '*Refresh*') {
            $taskRefreshId = [OceanLiteNative]::GetMenuItemID($taskAssetMenu, $taskItem)
            break
        }
    }
}
if ($null -eq $taskRefreshId) { throw 'Assets/Refresh command not found.' }
(Get-Item 'C:/Users/user/AppData/Local/Unity/Editor/Editor.log').Length | Set-Content tmp/ocean-lite-log-offset.txt
if (-not [OceanLiteNative]::PostMessage($taskUnity.MainWindowHandle, 273, [IntPtr]$taskRefreshId, [IntPtr]::Zero)) { throw 'Refresh failed.' }
Write-Output "Unity Assets/Refresh sent (ID $taskRefreshId)."
