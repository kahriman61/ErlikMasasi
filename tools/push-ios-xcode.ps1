# Builds/iOS altındaki Xcode projesini sıkıştırır, 90 MB'lık parçalara böler ve GitHub'daki `ios-xcode` dalına
# (yalnızca bu parçaları ve derleme iş akışını içeren tek commit'lik bir dal) zorla gönderir.
# Gönderim GitHub'da "iPhone (.ipa)" iş akışını başlatır. Kullanım: powershell -File tools/push-ios-xcode.ps1
param(
    [string]$Remote = "",
    [int]$PartMB = 90
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root "Builds\iOS"
if (-not (Test-Path (Join-Path $source "Unity-iPhone.xcodeproj"))) {
    throw "Xcode projesi yok: önce Unity'de Erlik > iPhone Xcode projesi üret."
}
if (-not $Remote) { $Remote = (git -C $root remote get-url origin).Trim() }

$work = Join-Path ([IO.Path]::GetTempPath()) ("erlik-ios-" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
New-Item -ItemType Directory -Path $work | Out-Null
try {
    $archive = Join-Path $work "xcode.tgz"
    Write-Host "Sıkıştırılıyor..."
    & tar -czf $archive -C (Join-Path $root "Builds") iOS
    if ($LASTEXITCODE -ne 0) { throw "tar başarısız" }
    $hash = (Get-FileHash $archive -Algorithm SHA256).Hash.ToLower()
    Write-Host ("Arşiv: {0:N0} MB" -f ((Get-Item $archive).Length / 1MB))

    $repo = Join-Path $work "repo"
    New-Item -ItemType Directory -Path $repo | Out-Null
    $buffer = New-Object byte[] (4MB)
    $reader = [IO.File]::OpenRead($archive)
    try {
        $index = 0
        while ($reader.Position -lt $reader.Length) {
            $part = Join-Path $repo ("xcode.tgz.part{0:D3}" -f $index)
            $output = [IO.File]::Create($part)
            try {
                $written = 0L
                $limit = [long]$PartMB * 1MB
                while ($written -lt $limit) {
                    $read = $reader.Read($buffer, 0, [Math]::Min($buffer.Length, $limit - $written))
                    if ($read -le 0) { break }
                    $output.Write($buffer, 0, $read)
                    $written += $read
                }
            } finally { $output.Close() }
            $index++
        }
    } finally { $reader.Close() }
    Write-Host "$index parça"
    Remove-Item $archive

    Set-Content -Path (Join-Path $repo "xcode.tgz.sha256") -Value $hash -NoNewline -Encoding ascii
    $wf = Join-Path $repo ".github\workflows"
    New-Item -ItemType Directory -Path $wf -Force | Out-Null
    Copy-Item (Join-Path $root ".github\workflows\ios-ipa.yml") $wf

    $commit = (git -C $root rev-parse --short HEAD).Trim()
    git -C $repo init -q -b ios-xcode
    git -C $repo add -A
    git -C $repo -c user.name="$(git -C $root config user.name)" -c user.email="$(git -C $root config user.email)" commit -q -m "Xcode project for iPhone build (from $commit)"
    Write-Host "Gönderiliyor ($Remote, ios-xcode)..."
    git -C $repo push --force $Remote ios-xcode
    if ($LASTEXITCODE -ne 0) { throw "git push başarısız" }
    Write-Host "Tamam. GitHub > Actions > iPhone (.ipa) çalışmaya başladı."
}
finally {
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}
