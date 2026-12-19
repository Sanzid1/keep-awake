# Builds KeepAwake.exe into <user profile>\KeepAwake and puts a shortcut on the desktop.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$dest = Join-Path $env:USERPROFILE 'KeepAwake'
$exe  = Join-Path $dest 'KeepAwake.exe'
$ico  = Join-Path $PSScriptRoot 'KeepAwake.ico'
$lnk  = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Keep Awake.lnk'

# Icon: white power symbol on a green disc, stored as PNG frames.
$sizes = 16, 32, 48, 256
$frames = foreach ($s in $sizes) {
    $bmp = New-Object Drawing.Bitmap $s, $s
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $green = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(22, 128, 74))
    $g.FillEllipse($green, 0, 0, $s - 1, $s - 1)
    $pen = New-Object Drawing.Pen ([Drawing.Color]::White), ([single]($s * 0.09))
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
    $g.DrawArc($pen, [single]($s * .27), [single]($s * .29), [single]($s * .46), [single]($s * .46), [single]-50, [single]280)
    $g.DrawLine($pen, [single]($s * .5), [single]($s * .2), [single]($s * .5), [single]($s * .48))
    $ms = New-Object IO.MemoryStream
    $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    , $ms.ToArray()
}
$w = New-Object IO.BinaryWriter ([IO.File]::Create($ico))
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $b = [byte]($sizes[$i] % 256)
    $w.Write($b); $w.Write($b); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$frames[$i].Length); $w.Write([uint32]$offset)
    $offset += $frames[$i].Length
}
foreach ($f in $frames) { $w.Write([byte[]]$f) }
$w.Close()

New-Item -ItemType Directory -Force $dest | Out-Null
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:winexe /optimize "/out:$exe" "/win32icon:$ico" /r:System.Windows.Forms.dll /r:System.Drawing.dll (Join-Path $PSScriptRoot 'KeepAwake.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compile failed' }

$s = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
$s.TargetPath = $exe
$s.WorkingDirectory = $dest
$s.Description = 'Keep Windows awake - on/off'
$s.Save()
"Built $exe"
"Shortcut $lnk"
