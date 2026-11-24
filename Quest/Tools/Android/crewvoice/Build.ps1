param([Parameter(Mandatory)][string]$AndroidJar,[Parameter(Mandatory)][string]$Jdk)
$ErrorActionPreference='Stop'
$stage=Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
$classes=Join-Path $stage 'classes'
New-Item -ItemType Directory -Path $classes -Force | Out-Null
$plugins=Join-Path $PSScriptRoot '../../../Assets/EMS/Plugins/Android'
New-Item -ItemType Directory -Path $plugins -Force | Out-Null
& (Join-Path $Jdk 'bin/javac.exe') --release 8 -classpath $AndroidJar -d $classes (Join-Path $PSScriptRoot 'PartnerSpeech.java')
if($LASTEXITCODE){throw 'Java compile failed'}
& (Join-Path $Jdk 'bin/jar.exe') cf (Join-Path $stage 'classes.jar') -C $classes .
if($LASTEXITCODE){throw 'JAR packaging failed'}
& (Join-Path $Jdk 'bin/jar.exe') cf (Join-Path $plugins 'ems-crew-voice.aar') -C $stage classes.jar -C $PSScriptRoot AndroidManifest.xml
if($LASTEXITCODE){throw 'AAR packaging failed'}

