Add-Type -TypeDefinition @"
using System;using System.Text;using System.Runtime.InteropServices;
public static class FarmStopNative {
[DllImport("user32.dll")] public static extern IntPtr GetMenu(IntPtr w);
[DllImport("user32.dll")] public static extern IntPtr GetSubMenu(IntPtr m,int i);
[DllImport("user32.dll")] public static extern int GetMenuItemCount(IntPtr m);
[DllImport("user32.dll")] public static extern uint GetMenuItemID(IntPtr m,int i);
[DllImport("user32.dll")] public static extern uint GetMenuState(IntPtr m,uint i,uint f);
[DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetMenuString(IntPtr m,uint i,StringBuilder b,int n,uint f);
[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr w,uint m,IntPtr p,IntPtr l);
}
"@
$taskUnity=Get-Process Unity | Where-Object { $_.MainWindowTitle -like 'FarmSimulator_HyperCasual -*' } | Select-Object -First 1
function Stop-TaskPlay([IntPtr]$taskMenu,[int]$taskDepth) {
 if ($taskDepth -gt 6) { return }
 for($taskIndex=0;$taskIndex -lt [FarmStopNative]::GetMenuItemCount($taskMenu);$taskIndex++) {
  $taskText=New-Object System.Text.StringBuilder 256
  $null=[FarmStopNative]::GetMenuString($taskMenu,[uint32]$taskIndex,$taskText,256,1024)
  $taskChild=[FarmStopNative]::GetSubMenu($taskMenu,$taskIndex)
  if($taskChild -ne [IntPtr]::Zero){Stop-TaskPlay $taskChild ($taskDepth+1)}
  if($taskText.ToString() -match '^&?Play(?:\t|$)') {
   $taskId=[FarmStopNative]::GetMenuItemID($taskMenu,$taskIndex)
   $taskFlags=[FarmStopNative]::GetMenuState($taskMenu,$taskId,0)
   if(($taskFlags -band 8) -ne 0){$null=[FarmStopNative]::PostMessage($taskUnity.MainWindowHandle,273,[IntPtr]$taskId,[IntPtr]::Zero);Write-Output 'Stopped task Play Mode.'}
   else {Write-Output 'Task Play Mode is already stopped.'}
  }
 }
}
Stop-TaskPlay ([FarmStopNative]::GetMenu($taskUnity.MainWindowHandle)) 0
