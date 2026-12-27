param([switch]$Test)
$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
    $net = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319"
    if (!(Test-Path "$net\csc.exe")) { throw "Install .NET Framework 4.8 on 64-bit Windows." }
    $source = "data\words.tsv"
    if (!(Test-Path $source)) { $source = "data\sample.tsv" }
    $rows = [IO.File]::ReadAllLines((Resolve-Path $source).Path, [Text.UTF8Encoding]::new($false,$true))
    $unique = @{}
    $i = 0
    foreach ($row in $rows) {
        $i++
        $fields = $row.Split([char]9)
        if ($fields.Count -ne 4 -or $fields -match '^\s*$') { throw "Expected four nonempty fields on line $i" }
        $unique[$fields[0]] = 1
    }
    if ($unique.Count -lt 2) { throw "Provide at least two different words." }
    Write-Host "Embedding $i entries from $source"
    $bin = (New-Item -ItemType Directory -Force -Path bin).FullName
    $stream = [IO.File]::Create("$bin\words.gz")
    try {
        $gzip = [IO.Compression.GzipStream]::new($stream,[IO.Compression.CompressionMode]::Compress)
        try {
            $bytes = [Text.Encoding]::UTF8.GetBytes(($rows -join [Environment]::NewLine))
            $gzip.Write($bytes,0,$bytes.Length)
        } finally { $gzip.Dispose() }
    } finally { $stream.Dispose() }
    & "$net\csc.exe" /nologo /target:winexe /optimize+ /out:bin\MotDuJour.exe /resource:bin\words.gz,words /resource:src\widget.xaml,ui /reference:"$net\WPF\WindowsBase.dll" /reference:"$net\WPF\PresentationCore.dll" /reference:"$net\WPF\PresentationFramework.dll" /reference:"$net\System.Xaml.dll" src\Mot.cs
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed." }
    if ($Test) {
        $dir = (New-Item -ItemType Directory -Path "$bin\test-$([guid]::NewGuid())").FullName
        $process = Start-Process "$bin\MotDuJour.exe" -ArgumentList "--test" -WorkingDirectory $dir -WindowStyle Hidden -PassThru -Wait
        if (Test-Path "$dir\error.txt") { throw (Get-Content "$dir\error.txt" -Raw) }
        if ($process.ExitCode -ne 0 -or !(Test-Path "$dir\passed.txt")) { throw "Test failed." }
        Get-Content "$dir\passed.txt"
    }
    Write-Host "Built $bin\MotDuJour.exe"
} finally { Pop-Location }

