$ErrorActionPreference='Stop'
Set-Location -LiteralPath 'D:\Unity Projects\shell'
Add-Type -Path ArtPreviews/SpiritTimerBorder/TimerRimAsset.cs -ReferencedAssemblies System.Drawing
[TimerRimAsset]::Build((Join-Path (Get-Location) 'Assets/Art/TitleScreen/ShellSoulTimerFrame.png'),'C:\Users\rimio\.codex\generated_images\01a237d1-6a74-74d2-a171-ef87f13818a0\exec-0741d43d-df48-40f4-bb70-5bbe649bf4ca.png',(Join-Path (Get-Location) 'Assets/Art/TitleScreen/ShellSoulTimerOuterNeon.png'))
[TimerRimAsset]::Preview((Join-Path (Get-Location) 'Assets/Art/TitleScreen/ShellSoulTimerOuterNeon.png'),(Join-Path (Get-Location) 'Assets/Art/TitleScreen/ShellSoulHudFill.png'),(Join-Path (Get-Location) 'ArtPreviews/SpiritTimerBorder/TimerHUD_OuterNeon_Preview.png'))
