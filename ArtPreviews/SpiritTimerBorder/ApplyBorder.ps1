param([Parameter(Mandatory=$true)][string]$GeneratedPath)
Set-Location -LiteralPath 'D:\Unity Projects\shell'
Add-Type -AssemblyName System.Drawing
$assetPath='Assets/Art/TitleScreen/ShellSoulHudFrameNeon.png'
$original=[System.Drawing.Bitmap]::new((Join-Path (Get-Location) 'Assets/Art/TitleScreen/ShellSoulHudFrame.png'))
$source=[System.Drawing.Bitmap]::new($GeneratedPath)
$result=[System.Drawing.Bitmap]::new(64,64,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=[System.Drawing.Graphics]::FromImage($result)
$g.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.CompositingMode=[System.Drawing.Drawing2D.CompositingMode]::SourceCopy
$g.DrawImage($source,[System.Drawing.Rectangle]::new(0,0,64,64))
$g.Dispose()
# Keep the existing frame's interior exactly; only the surrounding border is new.
for($y=14;$y -lt 50;$y++){for($x=14;$x -lt 50;$x++){$result.SetPixel($x,$y,$original.GetPixel($x,$y))}}
$result.Save((Join-Path (Get-Location) $assetPath),[System.Drawing.Imaging.ImageFormat]::Png)
$original.Dispose();$source.Dispose();$result.Dispose()
$guid=[Guid]::NewGuid().ToString('N')
$meta=[IO.File]::ReadAllText((Join-Path (Get-Location) 'Assets/Art/TitleScreen/ShellSoulHudFrame.png.meta'))
$meta=$meta -replace 'guid: c63d40f25796498a864e64ddb4c33ade',("guid: "+$guid)
[IO.File]::WriteAllText((Join-Path (Get-Location) ($assetPath+'.meta')),$meta,[Text.UTF8Encoding]::new($false))
$p=Join-Path (Get-Location) 'Assets/Prefabs/UI/GameHUD.prefab'
$s=[IO.File]::ReadAllText($p)
$start=$s.IndexOf('--- !u!114 &2218463488776460796')
$end=$s.IndexOf('--- !u!', $start+10)
if($start -lt 0 -or $end -lt 0){throw 'Timer background component missing'}
$part=$s.Substring($start,$end-$start)
if(-not $part.Contains('guid: c63d40f25796498a864e64ddb4c33ade')){throw 'Unexpected timer sprite'}
$new=$part.Replace('guid: c63d40f25796498a864e64ddb4c33ade',('guid: '+$guid))
$s=$s.Substring(0,$start)+$new+$s.Substring($end)
[IO.File]::WriteAllText($p,$s,[Text.UTF8Encoding]::new($false))
Write-Output ('Border-only sprite assigned: '+$guid)
