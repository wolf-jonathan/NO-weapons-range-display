param([string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option')
$ErrorActionPreference = 'Stop'
Add-Type -Path "$GamePath\BepInEx\core\Mono.Cecil.dll"
$repo = Split-Path $PSScriptRoot -Parent
$game = [Mono.Cecil.AssemblyDefinition]::ReadAssembly("$GamePath\NuclearOption_Data\Managed\Assembly-CSharp.dll")
$plugin = [Mono.Cecil.AssemblyDefinition]::ReadAssembly("$repo\src\bin\Release\net472\WeaponRangeHud.dll")
try {
    $hud = $game.MainModule.Types | Where-Object Name -eq 'CombatHUD'
    if (!($hud.Fields | Where-Object { $_.Name -eq 'topRightPanel' -and $_.FieldType.FullName -eq 'UnityEngine.GameObject' }) -or
        !($hud.Methods | Where-Object { $_.Name -eq 'LateUpdate' -and $_.Parameters.Count -eq 0 -and $_.ReturnType.FullName -eq 'System.Void' }) -or
        !($hud.Methods | Where-Object { $_.Name -eq 'RefreshSettings' -and $_.IsPublic -and $_.Parameters.Count -eq 0 -and $_.ReturnType.FullName -eq 'System.Void' })) {
        throw 'Vanilla panel visibility contract changed; inspect CombatHUD.'
    }
    $settings = $game.MainModule.Types | Where-Object Name -eq 'PlayerSettings'
    if (!($settings.Fields | Where-Object { $_.Name -eq 'hudWeapons' -and $_.IsPublic -and $_.IsStatic -and $_.FieldType.FullName -eq 'System.Int32' })) {
        throw 'Native weapon panel visibility setting changed.'
    }
    $panelHook = $plugin.MainModule.Types.CustomAttributes | Where-Object {
        $_.AttributeType.FullName -eq 'HarmonyLib.HarmonyPatch' -and
        $_.ConstructorArguments.Count -eq 2 -and
        $_.ConstructorArguments[0].Value.FullName -eq 'CombatHUD' -and
        $_.ConstructorArguments[1].Value -eq 'LateUpdate'
    }
    if (!$panelHook) { throw 'Missing vanilla panel visibility hook.' }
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
    foreach ($name in @('PhysicalWeaponIndicator', 'PhysicalCounterMeasureIndicator')) {
        $fullName = "NuclearOption.PhysicalHUD.$name"
        $type = $game.MainModule.Types | Where-Object FullName -eq $fullName
        if (!$type -or !($type.Methods | Where-Object { $_.Name -eq 'Initialize' -and $_.Parameters.Count -eq 1 -and $_.Parameters[0].ParameterType.FullName -eq 'Aircraft' })) {
            throw "Physical HUD initialization contract changed: $fullName"
        }
        $patch = $plugin.MainModule.Types.CustomAttributes | Where-Object {
            $_.AttributeType.FullName -eq 'HarmonyLib.HarmonyPatch' -and
            $_.ConstructorArguments.Count -eq 2 -and
            $_.ConstructorArguments[0].Value.FullName -eq $fullName -and
            $_.ConstructorArguments[1].Value -eq 'Initialize'
        }
        if (!$patch) { throw "Missing physical HUD hook: $fullName" }
        $fields = if ($name -eq 'PhysicalWeaponIndicator') {
            @{ weaponNameText = 'TMPro.TextMeshPro'; weaponAmmoText = 'TMPro.TextMeshPro'; activeStation = 'WeaponStation'; weaponImageRenderer = 'UnityEngine.MeshRenderer' }
        } else {
            @{ counterImage = 'UnityEngine.MeshRenderer' }
        }
        foreach ($field in $fields.Keys) {
            if (!($type.Fields | Where-Object { $_.Name -eq $field -and $_.FieldType.FullName -eq $fields[$field] })) {
                throw "Physical HUD field changed: $fullName.$field"
            }
        }
    }
    $requirements = $game.MainModule.Types | Where-Object Name -eq 'TargetRequirements'
    foreach ($field in @('minRange', 'maxRange')) {
        if (!($requirements.Fields | Where-Object { $_.Name -eq $field -and $_.FieldType.FullName -eq 'System.Single' })) {
            throw "Weapon targeting range contract changed: $field"
        }
    }
    Write-Host 'PASS: legacy and physical HUD hooks, reflected physical fields, and weapon range fields. Visual validation still required.'
} finally {
    $plugin.Dispose()
    $game.Dispose()
}
