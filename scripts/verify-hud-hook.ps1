param([string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option')
$ErrorActionPreference = 'Stop'
Add-Type -Path "$GamePath\BepInEx\core\Mono.Cecil.dll"
$repo = Split-Path $PSScriptRoot -Parent
$game = [Mono.Cecil.AssemblyDefinition]::ReadAssembly("$GamePath\NuclearOption_Data\Managed\Assembly-CSharp.dll")
$plugin = [Mono.Cecil.AssemblyDefinition]::ReadAssembly("$repo\src\bin\Release\net472\WeaponRangeHud.dll")
try {
    $hud = $game.MainModule.Types | Where-Object Name -eq 'CombatHUD'
    $show = $hud.Methods | Where-Object Name -eq 'ShowWeaponStation'
    $call = $show.Body.Instructions | Where-Object { $_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.FullName -eq 'System.Void WeaponStatus::SetCurrentStation(Aircraft,WeaponStation)' }
    if (!$call) { throw 'Game HUD station call changed; inspect the assembly.' }
    $hook = $plugin.MainModule.Types.CustomAttributes | Where-Object {
        $_.AttributeType.FullName -eq 'HarmonyLib.HarmonyPatch' -and
        $_.ConstructorArguments.Count -eq 2 -and
        $_.ConstructorArguments[0].Value.FullName -eq 'WeaponStatus' -and
        $_.ConstructorArguments[1].Value -eq 'SetCurrentStation'
    }
    if (!$hook) { throw 'FAIL: plugin does not hook the station method called by CombatHUD.' }
    Write-Host 'PASS: plugin hook matches CombatHUD station call. Visual validation still required.'
} finally {
    $plugin.Dispose()
    $game.Dispose()
}
