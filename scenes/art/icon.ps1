# The app icon, three stacked cards, sunset to sea:  powershell -File scenes/art/icon.ps1 [where to write it]
param($out = (Join-Path $PSScriptRoot 'app.ico'))
Add-Type -AssemblyName System.Drawing
function Draw($n){ $b=New-Object Drawing.Bitmap $n,$n; $g=[Drawing.Graphics]::FromImage($b); $g.SmoothingMode='AntiAlias'; $k=$n/256.0
 foreach($c in @(@(56,20,144,'#5A6BE8','#8A5BE0'),@(36,56,184,'#E8609A','#F09A5A'),@(16,96,224,'#2B8FE0','#35D0B8'))){ $x=$c[0]*$k;$y=$c[1]*$k;$w=$c[2]*$k;$h=140*$k;$r=56*$k; $p=New-Object Drawing.Drawing2D.GraphicsPath; $p.AddArc($x,$y,$r,$r,180,90);$p.AddArc($x+$w-$r,$y,$r,$r,270,90);$p.AddArc($x+$w-$r,$y+$h-$r,$r,$r,0,90);$p.AddArc($x,$y+$h-$r,$r,$r,90,90);$p.CloseFigure()
  $br=New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.RectangleF $x,$y,$w,$h),([Drawing.ColorTranslator]::FromHtml($c[3])),([Drawing.ColorTranslator]::FromHtml($c[4])),35; $g.FillPath($br,$p); $g.DrawPath((New-Object Drawing.Pen ([Drawing.Color]::FromArgb(150,15,17,22)),([single](7*$k))),$p) }
 $g.Dispose(); $m=New-Object IO.MemoryStream; $b.Save($m,[Drawing.Imaging.ImageFormat]::Png); ,$m.ToArray() }
$s=@(16,32,48,256); $d=$s|ForEach-Object{,(Draw $_)}; $o=New-Object IO.MemoryStream; $w=New-Object IO.BinaryWriter $o; $w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]$s.Count); $off=6+16*$s.Count
for($i=0;$i -lt $s.Count;$i++){ $w.Write([byte]($s[$i]%256));$w.Write([byte]($s[$i]%256));$w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]32);$w.Write([uint32]$d[$i].Length);$w.Write([uint32]$off);$off+=$d[$i].Length }
foreach($x in $d){$w.Write([byte[]]$x)}; [IO.File]::WriteAllBytes($out,$o.ToArray())
