@echo off
setlocal

set Stardeus_PATH=D:\Games\SteamLibrary\steamapps\common\Stardeus

set CSC_PATH=C:\Program Files (x86)\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe
if not exist "%CSC_PATH%" set CSC_PATH=C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe
if not exist "%CSC_PATH%" set CSC_PATH=C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe
if not exist "%CSC_PATH%" set CSC_PATH=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC_PATH%" set CSC_PATH=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe

if not exist "%CSC_PATH%" (
    echo ERROR: C# compiler not found!
    pause
    exit /b 1
)

if not exist "%Stardeus_PATH%\Stardeus_Data\Managed" (
    echo ERROR: Stardeus path not found: %Stardeus_PATH%
    pause
    exit /b 1
)

echo Compiling ExtendedImplants mod...
echo Using compiler: %CSC_PATH%
echo Using Stardeus path: %Stardeus_PATH%

REM Create Libraries directory if it doesn't exist
if not exist "Libraries" mkdir Libraries

REM Create response file with references
set RESPONSE_FILE=%TEMP%\ExtendedImplants_compile.rsp
echo /target:library > "%RESPONSE_FILE%"
echo /out:Libraries\ExtendedImplants.dll >> "%RESPONSE_FILE%"
echo /platform:x64 >> "%RESPONSE_FILE%"
echo /nologo >> "%RESPONSE_FILE%"
echo /nowarn:0169,0649,0414,0219,0162,0168,0642,0108,0114,0628,0649,0169,0414,0219,0162,0168,0642,0108,0114,0628 >> "%RESPONSE_FILE%"
echo /nostdlib+ >> "%RESPONSE_FILE%"
echo /noconfig >> "%RESPONSE_FILE%"
echo /langversion:9 >> "%RESPONSE_FILE%"

REM Add all DLL references
for %%f in ("%Stardeus_PATH%\Stardeus_Data\Managed\*.dll") do (
    echo /reference:"%%f" >> "%RESPONSE_FILE%"
)

REM Add source files
echo Code\ExtendedImplantsSys.cs >> "%RESPONSE_FILE%"
echo Code\ImplantSplitterComp.cs >> "%RESPONSE_FILE%"
echo Code\ImplantSplitterUI.cs >> "%RESPONSE_FILE%"
echo Code\HarmonyInit.cs >> "%RESPONSE_FILE%"
echo Code\BodyPartSlotUIPatch.cs >> "%RESPONSE_FILE%"
echo Code\BodyPartSlotInstallPatch.cs >> "%RESPONSE_FILE%"
echo Code\BodyPartSlotRemovePatch.cs >> "%RESPONSE_FILE%"
echo Code\SurgicalOperationRegisterPatch.cs >> "%RESPONSE_FILE%"
echo Code\BodyDataLoadPatch.cs >> "%RESPONSE_FILE%"
echo Code\BionicEnergyShieldResistancePatch.cs >> "%RESPONSE_FILE%"
echo Code\BloodFiltrationPatch.cs >> "%RESPONSE_FILE%"
echo Code\RegeneratorPatch.cs >> "%RESPONSE_FILE%"
echo Code\ImmunomodulatorPatch.cs >> "%RESPONSE_FILE%"
echo Code\HappinessChipComp.cs >> "%RESPONSE_FILE%"
echo Code\HappinessChipMoodPatch.cs >> "%RESPONSE_FILE%"
echo Code\HappinessChipMentalHealthPatch.cs >> "%RESPONSE_FILE%"
echo Code\SplitterCompWrapper.cs >> "%RESPONSE_FILE%"
echo Code\ImplantLevelUtils.cs >> "%RESPONSE_FILE%"
echo Code\ImplantConfigLoader.cs >> "%RESPONSE_FILE%"

REM Compile using response file
"%CSC_PATH%" @"%RESPONSE_FILE%"
set COMPILE_RESULT=%ERRORLEVEL%

REM Clean up
del "%RESPONSE_FILE%" 2>nul

if %COMPILE_RESULT% NEQ 0 (
    echo.
    echo ERROR: Compilation failed with exit code %COMPILE_RESULT%!
    pause
    exit /b 1
)

if not exist "Libraries\ExtendedImplants.dll" (
    echo.
    echo ERROR: DLL file was not created!
    pause
    exit /b 1
)

echo.
echo SUCCESS: Mod compiled successfully!
echo Output: Libraries\ExtendedImplants.dll

pause

