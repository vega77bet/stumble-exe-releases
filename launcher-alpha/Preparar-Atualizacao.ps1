param([string]$Game='C:\Users\USER\Downloads\stumble exe realllllll\stumble exe realllllll',[string]$Version=(Get-Date -Format 'yyyy.MM.dd.HHmmss'),[string]$ExeAjustes='')
$ErrorActionPreference='Stop'
if($Version -notmatch '^[a-zA-Z0-9._-]+$'){throw 'Invalid version'}
$root=Join-Path (Split-Path -Parent $PSScriptRoot) 'feed'
$dir=Join-Path $root 'files'
New-Item -ItemType Directory -Path $dir -Force | Out-Null
$key=Join-Path $env:LOCALAPPDATA 'StumbleEXE-Publisher\private.xml'
if(!(Test-Path $key)){throw 'Private signing key missing'}
$paths=@('Mods/StumbleEXE.dll','UserData/SkinEditor-dev/SkinEditor.dll','Plugins/ShopNavigationFix.dll','Plugins/ExeAjustes.dll','UserData/EXE-Unique/unique.dat','UserData/EXE-Unique/PHANTEXE.png')
$lines=@("version=$Version")
foreach($rel in $paths){
 $src=if($rel -eq 'Plugins/ExeAjustes.dll' -and $ExeAjustes){$ExeAjustes}else{Join-Path $Game ($rel.Replace('/','\'))}
 if(!(Test-Path -LiteralPath $src -PathType Leaf)){throw "Missing $rel"}
 $hash=(Get-FileHash -LiteralPath $src -Algorithm SHA256).Hash.ToLowerInvariant()
 $dst=Join-Path $dir "$hash.bin"
 if(!(Test-Path $dst)){Copy-Item -LiteralPath $src -Destination "$dst.tmp" -Force; if((Get-FileHash "$dst.tmp").Hash.ToLowerInvariant() -ne $hash){throw 'Source changed during copy'};Move-Item "$dst.tmp" $dst -Force}
 if((Get-FileHash $dst).Hash.ToLowerInvariant() -ne $hash){throw 'Existing payload corrupt'}
 $lines+= "$rel|$hash"
}
$bytes=[Text.UTF8Encoding]::new($false).GetBytes(($lines -join "`n")+"`n")
$rsa=[Security.Cryptography.RSACryptoServiceProvider]::new(2048,[Security.Cryptography.CspParameters]::new(24));$rsa.PersistKeyInCsp=$false
try{
 $rsa.FromXmlString([IO.File]::ReadAllText($key))
 $sig=$rsa.SignData($bytes,[Security.Cryptography.CryptoConfig]::MapNameToOID('SHA256'))
 $installPath=Join-Path $root 'install.txt'
 if(!(Test-Path -LiteralPath $installPath -PathType Leaf)){throw 'Installation manifest missing'}
 $installBytes=[IO.File]::ReadAllBytes($installPath)
 $installSig=$rsa.SignData($installBytes,[Security.Cryptography.CryptoConfig]::MapNameToOID('SHA256'))
}finally{$rsa.Dispose()}
[IO.File]::WriteAllBytes("$root\manifest.txt.tmp",$bytes)
[IO.File]::WriteAllText("$root\manifest.sig.tmp",[Convert]::ToBase64String($sig))
[IO.File]::WriteAllText("$root\install.sig.tmp",[Convert]::ToBase64String($installSig))
Move-Item "$root\manifest.txt.tmp" "$root\manifest.txt" -Force
Move-Item "$root\manifest.sig.tmp" "$root\manifest.sig" -Force
Move-Item "$root\install.sig.tmp" "$root\install.sig" -Force
Write-Host "Release $Version preparada em $root"
Write-Host 'Publique a pasta feed no servidor HTTPS (arquivos primeiro, manifesto e assinatura por ultimo).'
