# Genera el archivo .aab de TeTe para Google Play, firmado. No guarda ni muestra la clave.
# Uso, desde la carpeta del proyecto:
#   powershell -ExecutionPolicy Bypass -File scripts\build-play.ps1
param([string]$Firma, [string]$Alias)
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

if (-not $Firma) {
    $carpeta = Join-Path $env:LOCALAPPDATA 'Xamarin\Mono for Android\Keystore'
    $firmas = @(Get-ChildItem $carpeta -Recurse -Filter *.keystore -ErrorAction SilentlyContinue)
    if ($firmas.Count -eq 0) { throw "No encuentro tu archivo de firma. Indica la ruta con -Firma y el nombre con -Alias." }
    if ($firmas.Count -eq 1) { $elegida = $firmas[0] }
    else {
        for ($i = 0; $i -lt $firmas.Count; $i++) { Write-Host "$($i + 1). $($firmas[$i].BaseName)" }
        $elegida = $firmas[[int](Read-Host 'Numero de la firma que usas para TeTe') - 1]
    }
    $Firma = $elegida.FullName
}
if (-not $Alias) { $Alias = [IO.Path]::GetFileNameWithoutExtension($Firma) }
Write-Host "Firma: $Alias"

$segura = Read-Host 'Clave de la firma' -AsSecureString
$puntero = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($segura)
try {
    $env:TETE_CLAVE = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($puntero)

    # Desde cero, para no mezclar esta version con la completa.
    Remove-Item 'obj\Release', 'bin\Release' -Recurse -Force -ErrorAction SilentlyContinue
    dotnet publish CommIA.csproj -f net10.0-android -c Release -p:Tienda=true -p:AndroidKeyStore=true "-p:AndroidSigningKeyStore=$Firma" "-p:AndroidSigningKeyAlias=$Alias" -p:AndroidSigningKeyPass=env:TETE_CLAVE -p:AndroidSigningStorePass=env:TETE_CLAVE
    if ($LASTEXITCODE -ne 0) { throw 'No se ha podido generar. Copia los errores de arriba.' }
}
finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($puntero)
    Remove-Item Env:TETE_CLAVE -ErrorAction SilentlyContinue
}

$version = ([xml](Get-Content CommIA.csproj -Raw)).SelectSingleNode('//ApplicationDisplayVersion').InnerText
$salida = Get-ChildItem 'bin\Release' -Recurse -Filter *-Signed.aab | Select-Object -First 1
if (-not $salida) { throw 'No aparece el archivo .aab firmado.' }

# Se comprueba que no lleva los permisos que no debe llevar.
$manifiesto = Get-ChildItem 'obj\Release' -Recurse -Filter AndroidManifest.xml | Where-Object { $_.FullName -match '\\android\\AndroidManifest\.xml$' } | Select-Object -First 1
if ($manifiesto) {
    $mal = Select-String -Path $manifiesto.FullName -Pattern 'SEND_SMS|ACCESS_FINE_LOCATION|ACCESS_COARSE_LOCATION'
    if ($mal) { throw 'El archivo lleva permisos de SMS o ubicacion. No lo subas.' }
    Write-Host 'Sin permisos de SMS ni ubicacion: bien.'
}
else { Write-Warning 'No he podido comprobar los permisos. Miralos en Play Console al subirlo.' }

$destino = Join-Path $HOME "Downloads\TeTe-$version-play.aab"
Copy-Item $salida.FullName $destino -Force
Remove-Item 'obj\Release', 'bin\Release' -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "Listo: $destino"
