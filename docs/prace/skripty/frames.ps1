param([string]$Video,[string]$Out,[double]$From=0,[double]$To=0,[int]$N=12,[int]$Cols=3,[int]$W=640,[double]$CropX=0,[double]$CropY=0,[double]$CropW=1,[double]$CropH=1)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime, System.Drawing
[void][Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime]
[void][Windows.Media.Editing.MediaClip,Windows.Media.Editing,ContentType=WindowsRuntime]
[void][Windows.Media.Editing.MediaComposition,Windows.Media.Editing,ContentType=WindowsRuntime]
[void][Windows.Graphics.Imaging.ImageStream,Windows.Graphics,ContentType=WindowsRuntime]
$as=([System.WindowsRuntimeSystemExtensions].GetMethods() | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
function Wait-Op($op,$t){ $k=$as.MakeGenericMethod($t).Invoke($null,@($op)); [void]$k.Wait(60000); $k.Result }
$f=Wait-Op ([Windows.Storage.StorageFile]::GetFileFromPathAsync($Video)) ([Windows.Storage.StorageFile])
$c=Wait-Op ([Windows.Media.Editing.MediaClip]::CreateFromFileAsync($f)) ([Windows.Media.Editing.MediaClip])
$p=$c.GetVideoEncodingProperties(); $D=$c.OriginalDuration.TotalSeconds; if($To -le 0){$To=$D}
$m=New-Object Windows.Media.Editing.MediaComposition
$clips=[Windows.Media.Editing.MediaComposition].GetProperty('Clips').GetValue($m)
[void][System.Collections.Generic.ICollection[Windows.Media.Editing.MediaClip]].GetMethod('Add').Invoke($clips,@($c))
$fw=[int]$p.Width; $fh=[int]$p.Height; $h=[int]($W*($fh*$CropH)/($fw*$CropW))
$o=New-Object Drawing.Bitmap ($Cols*$W),([int][math]::Ceiling($N/$Cols)*$h); $g=[Drawing.Graphics]::FromImage($o); $font=New-Object Drawing.Font 'Arial',18
for($i=0;$i -lt $N;$i++){ $t=$From+($To-$From)*($i+0.5)/$N
 $th=Wait-Op ($m.GetThumbnailAsync([TimeSpan]::FromSeconds($t),$fw,$fh,[Windows.Media.Editing.VideoFramePrecision]::NearestFrame)) ([Windows.Graphics.Imaging.ImageStream])
 $b=[Drawing.Image]::FromStream([System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($th))
 $x=($i%$Cols)*$W; $y=[math]::Floor($i/$Cols)*$h
 $g.DrawImage($b,(New-Object Drawing.Rectangle $x,$y,$W,$h),(New-Object Drawing.Rectangle ([int]($CropX*$fw)),([int]($CropY*$fh)),([int]($CropW*$fw)),([int]($CropH*$fh))),[Drawing.GraphicsUnit]::Pixel)
 $g.DrawString(('{0:0.00}s' -f $t),$font,[Drawing.Brushes]::Yellow,$x+5,$y+5); $b.Dispose() }
$o.Save($Out); "ok $D s"
