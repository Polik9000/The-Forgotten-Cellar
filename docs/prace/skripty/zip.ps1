param($src,$out)
Add-Type -AssemblyName System.IO.Compression,System.IO.Compression.FileSystem
$z=[IO.Compression.ZipFile]::Open($out,'Create')
Get-ChildItem $src -Recurse -File | ?{$_.FullName -notmatch 'DoNotShip|BackUpThisFolder|\.pdb$'} | %{ $rel='The Forgotten Cellar/'+$_.FullName.Substring($src.Length+1).Replace('\','/'); [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z,$_.FullName,$rel) }
"$($z.Entries.Count) souboru"; $z.Dispose()
