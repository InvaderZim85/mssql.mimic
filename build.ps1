param(
    [string]$ProjectFile = ".\MsSql.Mimic\MsSql.Mimic.csproj",
    [string]$Configuration = "Release",
    [switch]$Build,
    # Builds the setup with Inno Setup after the build (implies -Build)
    [switch]$Installer,
    # Path of the Inno Setup script (if empty, the script is searched in the repository)
    [string]$SetupScript = "",
    # Path of the Inno Setup compiler ISCC.exe (if empty, it is searched automatically)
    [string]$InnoSetupCompiler = "",
    # Output directory of the setup
    [string]$InstallerOutput = ".\installer-output"
)

$ErrorActionPreference = "Stop"

# The installer needs a fresh build
if ($Installer) {
    $Build = $true
}

$script:CurrentStep = 0
$script:TotalSteps = if ($Installer) { 9 } elseif ($Build) { 7 } else { 4 }
$activity = if ($Installer) { "Versioning, build and installer" } elseif ($Build) { "Versioning and build" } else { "Versioning" }

function Write-Step {
    param(
        [string]$Message
    )

    Write-Host $Message -ForegroundColor Cyan
}

function Write-Success {
    param(
        [string]$Message
    )

    Write-Host $Message -ForegroundColor Green
}

function Write-Warning {
    param(
        [string]$Message
    )

    Write-Host $Message -ForegroundColor DarkYellow
}

function Write-Error {
    param(
        [string]$Message
    )

    Write-Host $Message -ForegroundColor Red
}

function Show-ProgressStep {
    param(
        [string]$Activity,
        [string]$Status
    )

    $script:CurrentStep++

    # Fix: was "$scrip:CurrentStep" (typo, the progress was always 0 %)
    $percentComplete = [int](($script:CurrentStep / $script:TotalSteps) * 100)

    Write-Progress `
        -Activity $Activity `
        -Status $Status `
        -PercentComplete $percentComplete
}

function Set-OrCreateElement {
    param(
        [xml]$XmlDocument,
        [System.Xml.XmlElement]$Parent,
        [string]$Name,
        [string]$Value
    )

    $element = $Parent.SelectSingleNode($Name)

    if ($null -eq $element) {
        $element = $XmlDocument.CreateElement($Name)
        [void]$Parent.AppendChild($element)
    }

    $element.InnerText = $Value
}

function Find-SetupScript {
    param(
        [string]$Path
    )

    if (-not [string]::IsNullOrWhiteSpace($Path)) {
        if (-not (Test-Path $Path)) {
            throw "Inno Setup script was not found: $Path"
        }

        return (Resolve-Path $Path).Path
    }

    # Search the repository (without build output folders)
    $found = Get-ChildItem -Path $PSScriptRoot -Filter "*.iss" -File -Recurse |
        Where-Object { $_.FullName -notmatch '\\(bin|obj|publish|installer-output)\\' } |
        Select-Object -First 1

    if ($null -eq $found) {
        throw "No Inno Setup script (*.iss) was found. Use the parameter -SetupScript."
    }

    return $found.FullName
}

function Find-InnoSetupCompiler {
    param(
        [string]$Path
    )

    # 1. Parameter
    if (-not [string]::IsNullOrWhiteSpace($Path)) {
        if (-not (Test-Path $Path)) {
            throw "Inno Setup compiler was not found: $Path"
        }

        return (Resolve-Path $Path).Path
    }

    # 2. PATH variable
    $command = Get-Command "ISCC.exe" -ErrorAction SilentlyContinue
    if ($null -ne $command) {
        return $command.Source
    }

    # 3. Registry (uninstall entry of Inno Setup, machine and user installation)
    $uninstallKeys = @(
        "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup*_is1",
        "HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup*_is1",
        "HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup*_is1"
    )

    foreach ($key in $uninstallKeys) {
        $entries = Get-ItemProperty -Path $key -ErrorAction SilentlyContinue | Sort-Object DisplayVersion -Descending

        foreach ($entry in $entries) {
            if ($entry.InstallLocation) {
                $candidate = Join-Path $entry.InstallLocation "ISCC.exe"
                if (Test-Path $candidate) {
                    return $candidate
                }
            }
        }
    }

    # 4. Default installation folders
    $folders = @(${env:ProgramFiles(x86)}, $env:ProgramFiles, (Join-Path $env:LOCALAPPDATA "Programs")) |
        Where-Object { $_ }

    foreach ($folder in $folders) {
        $candidate = Get-ChildItem -Path (Join-Path $folder "Inno Setup*\ISCC.exe") -ErrorAction SilentlyContinue |
            Sort-Object FullName -Descending |
            Select-Object -First 1

        if ($null -ne $candidate) {
            return $candidate.FullName
        }
    }

    throw "The Inno Setup compiler (ISCC.exe) was not found. Install Inno Setup or use the parameter -InnoSetupCompiler."
}

try {
    Show-ProgressStep `
        -Activity $activity `
        -Status "Check project file..."

    Write-Step "Check project file..."

    if (-not (Test-Path $ProjectFile)) {
        throw "Project file was not found: $ProjectFile"
    }

    Write-Success "Project file found: $ProjectFile"

    Show-ProgressStep `
        -Activity $activity `
        -Status "Generate version number..."

    Write-Step "Generate version number..."

    $now = Get-Date

    $major = [int]($now.ToString("yy"))
    $minor = [int]$now.Month
    $buildNumber = [int]$now.Day
    $revision = [int]($now.Hour * 60 + $now.Minute)

    $version = "$major.$minor.$buildNumber.$revision"

    Write-Success "Version number generated: $version"

    Show-ProgressStep `
        -Activity $activity `
        -Status "Read project file..."

    Write-Step "Read project file..."

    [xml]$projectXml = Get-Content $ProjectFile

    $propertyGroup = $projectXml.Project.PropertyGroup | Select-Object -First 1

    if ($null -eq $propertyGroup) {
        throw "No PropertyGroup was found in the project file."
    }

    Write-Success "Project file succesfully loaded."

    Show-ProgressStep `
        -Activity $activity `
        -Status "Update version information..."

    Write-Step "Update version information..."

    # Update the version number
    Set-OrCreateElement -XmlDocument $projectXml -Parent $propertyGroup -Name "Version" -Value $version
    Set-OrCreateElement -XmlDocument $projectXml -Parent $propertyGroup -Name "AssemblyVersion" -Value $version
    Set-OrCreateElement -XmlDocument $projectXml -Parent $propertyGroup -Name "FileVersion" -Value $version
    Set-OrCreateElement -XmlDocument $projectXml -Parent $propertyGroup -Name "InformationalVersion" -Value $version

    $projectXml.Save((Resolve-Path $ProjectFile))

    Write-Success "Version information successfully updated."

    if ($Build) {
        Show-ProgressStep `
            -Activity $activity `
            -Status "Start build..."

        Write-Step "Start build..."

        $projectDirectory = Split-Path $ProjectFile -Parent
        $publishDirectory = Join-Path $projectDirectory "publish\$Configuration"

        # Remove the old build, otherwise outdated files would end up in the installer
        if (Test-Path $publishDirectory) {
            Remove-Item -Path $publishDirectory -Recurse -Force
        }

        dotnet publish $ProjectFile `
            --configuration $Configuration `
            --runtime win-x64 `
            --self-contained false `
            --output $publishDirectory `
            -p:PublishSingleFile=true `
            -p:DebugType=None `
            -p:DebugSymbols=false

        if ($LASTEXITCODE -ne 0) {
            throw "Build failed."
        }

        Write-Success "Build has been successfully completed."

        Show-ProgressStep `
            -Activity $activity `
            -Status "Check publish directory..."

        Write-Step "Check publish directory..."

        if (-not (Test-Path $publishDirectory)) {
            New-Item -Path $publishDirectory -ItemType Directory -Force
        }

        Write-Success "Publish directory found: $publishDirectory"

        Show-ProgressStep `
            -Activity $activity `
            -Status "Search for generated EXE..."

        Write-Step "Search for generated EXE..."

        $exeFiles = Get-ChildItem $publishDirectory -Filter "*.exe" -File

        if ($exeFiles.Count -eq 1) {
            Write-Success "Generated EXE: $($exeFiles[0].FullName)"
        }
        elseif ($exeFiles.Count -gt 1) {
            Write-Warning "Multiple EXE files found:"

            $exeFiles | ForEach-Object {
                Write-Warning $_.FullName
            }
        }
        else {
            Write-Warning "No EXE found in the publish directory"
        }
    }

    if ($Installer) {
        Show-ProgressStep `
            -Activity $activity `
            -Status "Search Inno Setup..."

        Write-Step "Search Inno Setup..."

        $setupScriptPath = Find-SetupScript -Path $SetupScript
        $compiler = Find-InnoSetupCompiler -Path $InnoSetupCompiler

        Write-Success "Inno Setup script: $setupScriptPath"
        Write-Success "Inno Setup compiler: $compiler"

        Show-ProgressStep `
            -Activity $activity `
            -Status "Build installer..."

        Write-Step "Build installer..."

        $publishFullPath = (Resolve-Path $publishDirectory).Path

        if (-not (Test-Path $InstallerOutput)) {
            New-Item -Path $InstallerOutput -ItemType Directory -Force | Out-Null
        }

        $outputFullPath = (Resolve-Path $InstallerOutput).Path

        # The script reads the version from APP_VERSION
        $env:APP_VERSION = $version

        # /D = defines for the script, /O = output directory, /Qp = quiet with progress
        & $compiler `
            "/DPublishDir=$publishFullPath" `
            "/O$outputFullPath" `
            "/Qp" `
            $setupScriptPath

        if ($LASTEXITCODE -ne 0) {
            throw "Installer build failed (ISCC exit code $LASTEXITCODE)."
        }

        $setupFile = Get-ChildItem -Path $outputFullPath -Filter "*.exe" -File |
            Sort-Object LastWriteTime -Descending |
            Select-Object -First 1

        Write-Success "Installer has been successfully created: $($setupFile.FullName)"
        Write-Success "GitHub release: tag 'v$version', asset '$($setupFile.Name)'"
    }

    Write-Progress `
        -Activity $activity `
        -Completed

    Write-Success "Script completed successfully."
}
catch {
    Write-Progress `
        -Activity $activity `
        -Completed

    Write-Error "Error: $($_.Exception.Message)"
    exit 1
}
finally {
    Remove-Item Env:\APP_VERSION -ErrorAction SilentlyContinue
}
